using Floris.Helpers;
using Floris.Models;
using Floris.Services;
using Floris.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Floris.Controllers
{
    /// <summary>Контроллер учётной записи: регистрация, вход, выход, профиль.</summary>
    public class AccountController : Controller
    {
        private readonly IAccountService _accounts;
        private readonly ILogger<AccountController> _logger;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="accounts">Сервис учётных записей.</param>
        /// <param name="logger">Журнал событий.</param>
        public AccountController(IAccountService accounts, ILogger<AccountController> logger)
        {
            _accounts = accounts;
            _logger = logger;
        }

        /// <summary>Показывает форму входа.</summary>
        /// <param name="returnUrl">Адрес, на который вернуться после входа.</param>
        /// <returns>Форма входа или переход на главную, если пользователь уже вошёл.</returns>
        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectAfterAuth(returnUrl);
            }
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        /// <summary>Выполняет вход.</summary>
        /// <param name="model">Данные формы входа.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход после входа или форма с сообщением об ошибке.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _accounts.LoginAsync(model.Email, model.Password, ct);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Неудачная попытка входа для {Email}", model.Email);
                ModelState.AddModelError(string.Empty, result.Error ?? "Не удалось войти.");
                return View(model);
            }

            await SignInAsync(result.User!, model.RememberMe);
            _logger.LogInformation("Пользователь {Email} вошёл в систему", result.User!.Email);
            return RedirectAfterAuth(model.ReturnUrl);
        }

        /// <summary>Показывает форму регистрации.</summary>
        /// <returns>Форма регистрации или переход на главную, если пользователь уже вошёл.</returns>
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new RegisterViewModel());
        }

        /// <summary>Регистрирует клиента и сразу выполняет вход.</summary>
        /// <param name="model">Данные формы регистрации.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход на главную или форма с сообщением об ошибке.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _accounts.RegisterAsync(model, ct);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Не удалось зарегистрироваться.");
                return View(model);
            }

            await SignInAsync(result.User!, isPersistent: false);
            _logger.LogInformation("Зарегистрирован новый клиент {Email}", result.User!.Email);
            return RedirectToAction("Index", "Home");
        }

        /// <summary>Выполняет выход.</summary>
        /// <returns>Переход на главную.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        /// <summary>Профиль текущего пользователя.</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница профиля.</returns>
        [Authorize]
        public async Task<IActionResult> Profile(CancellationToken ct)
        {
            var userId = User.GetUserId();
            var user = userId.HasValue ? await _accounts.GetByIdAsync(userId.Value, ct) : null;
            if (user == null)
            {
                // Пользователь удалён из базы, а cookie осталась: выходим.
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login");
            }

            return View(ProfileViewModel.FromUser(user));
        }

        /// <summary>Форма редактирования профиля.</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Форма с текущими данными.</returns>
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(CancellationToken ct)
        {
            var userId = User.GetUserId();
            var user = userId.HasValue ? await _accounts.GetByIdAsync(userId.Value, ct) : null;
            if (user == null) return RedirectToAction("Login");

            return View(new ProfileEditViewModel
            {
                FirstName = user.FirstName ?? string.Empty,
                LastName = user.LastName,
                Phone = user.Phone
            });
        }

        /// <summary>Сохраняет изменения профиля.</summary>
        /// <param name="model">Данные формы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход в профиль или форма с ошибками.</returns>
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditViewModel model, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return RedirectToAction("Login");
            if (!ModelState.IsValid) return View(model);

            var result = await _accounts.UpdateProfileAsync(userId.Value, model, ct);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Message ?? "Не удалось сохранить профиль.");
                return View(model);
            }

            await RefreshSignInAsync(userId.Value, ct);
            TempData["FlashSuccess"] = result.Message;
            return RedirectToAction(nameof(Profile));
        }

        /// <summary>Форма смены пароля.</summary>
        /// <returns>Пустая форма.</returns>
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        /// <summary>Меняет пароль.</summary>
        /// <param name="model">Данные формы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход в профиль или форма с ошибками.</returns>
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return RedirectToAction("Login");
            if (!ModelState.IsValid) return View(model);

            var result = await _accounts.ChangePasswordAsync(userId.Value, model.CurrentPassword, model.NewPassword, ct);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), result.Message ?? "Не удалось сменить пароль.");
                return View(model);
            }

            _logger.LogInformation("Пользователь {UserId} сменил пароль", userId.Value);
            TempData["FlashSuccess"] = result.Message;
            return RedirectToAction(nameof(Profile));
        }

        /// <summary>Страница «Доступ запрещён» (недостаточно прав для раздела).</summary>
        /// <returns>Страница с кодом 403.</returns>
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        /// <summary>Сохраняет данные пользователя в cookie авторизации.</summary>
        /// <param name="user">Пользователь с загруженной ролью.</param>
        /// <param name="isPersistent">Сохранять ли вход после закрытия браузера.</param>
        private Task SignInAsync(Models.User user, bool isPersistent)
        {
            return HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                UserClaims.Create(user),
                new AuthenticationProperties { IsPersistent = isPersistent });
        }

        /// <summary>Обновляет cookie входа (например, после смены имени), сохраняя настройку «Запомнить меня».</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        private async Task RefreshSignInAsync(int userId, CancellationToken ct)
        {
            var user = await _accounts.GetByIdAsync(userId, ct);
            if (user == null) return;

            var current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                UserClaims.Create(user),
                current.Properties ?? new AuthenticationProperties());
        }

        /// <summary>Возвращает пользователя на локальный адрес или на главную (защита от перенаправления на чужие сайты).</summary>
        /// <param name="returnUrl">Адрес возврата.</param>
        /// <returns>Результат перенаправления.</returns>
        private IActionResult RedirectAfterAuth(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }
    }
}
