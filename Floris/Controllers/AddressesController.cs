using Floris.Helpers;
using Floris.Models;
using Floris.Services;
using Floris.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Floris.Controllers
{
    /// <summary>Контроллер адресов доставки текущего пользователя.</summary>
    [Authorize]
    public class AddressesController : Controller
    {
        private readonly IAddressService _addresses;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="addresses">Сервис адресов.</param>
        public AddressesController(IAddressService addresses)
        {
            _addresses = addresses;
        }

        /// <summary>Список адресов и форма добавления нового.</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница адресов.</returns>
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            ViewBag.Addresses = await _addresses.GetUserAddressesAsync(userId.Value, ct);
            return View(new AddressFormViewModel());
        }

        /// <summary>Добавляет новый адрес.</summary>
        /// <param name="model">Данные формы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход к списку или форма с ошибками.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AddressFormViewModel model, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            model.Id = 0;
            if (ModelState.IsValid)
            {
                var result = await _addresses.SaveAsync(userId.Value, model, ct);
                if (result.Succeeded)
                {
                    TempData["FlashSuccess"] = result.Message;
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, result.Message ?? "Не удалось сохранить адрес.");
            }

            ViewBag.Addresses = await _addresses.GetUserAddressesAsync(userId.Value, ct);
            return View(model);
        }

        /// <summary>Форма редактирования адреса.</summary>
        /// <param name="id">Идентификатор адреса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Форма или 404, если адреса нет либо он чужой.</returns>
        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            var address = await _addresses.GetAsync(userId.Value, id, ct);
            if (address == null) return NotFound();

            return View(new AddressFormViewModel
            {
                Id = address.Id,
                Title = address.Title,
                FullAddress = address.FullAddress,
                IsDefault = address.IsDefault
            });
        }

        /// <summary>Сохраняет изменения адреса.</summary>
        /// <param name="model">Данные формы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход к списку или форма с ошибками.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AddressFormViewModel model, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            if (ModelState.IsValid)
            {
                var result = await _addresses.SaveAsync(userId.Value, model, ct);
                if (result.Succeeded)
                {
                    TempData["FlashSuccess"] = result.Message;
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, result.Message ?? "Не удалось сохранить адрес.");
            }
            return View(model);
        }

        /// <summary>Удаляет адрес.</summary>
        /// <param name="id">Идентификатор адреса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход к списку.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            var result = await _addresses.DeleteAsync(userId.Value, id, ct);
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Делает адрес адресом по умолчанию.</summary>
        /// <param name="id">Идентификатор адреса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход к списку.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(int id, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            var result = await _addresses.SetDefaultAsync(userId.Value, id, ct);
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
