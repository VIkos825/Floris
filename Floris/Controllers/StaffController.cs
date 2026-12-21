using Floris.Helpers;
using Floris.Models;
using Floris.Services;
using Floris.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Floris.Controllers
{
    /// <summary>Панель сотрудников: заказы для флориста, курьера и администратора (права ограничены ролью и магазином).</summary>
    [Authorize(Roles = RoleNames.Florist + "," + RoleNames.Courier + "," + RoleNames.Admin)]
    public class StaffController : Controller
    {
        private readonly IStaffOrderService _orders;
        private readonly IStoreService _stores;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="orders">Сервис заказов для сотрудников.</param>
        /// <param name="stores">Сервис магазинов.</param>
        public StaffController(IStaffOrderService orders, IStoreService stores)
        {
            _orders = orders;
            _stores = stores;
        }

        /// <summary>Список заказов.</summary>
        /// <param name="filter">Фильтр из строки запроса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница списка заказов.</returns>
        [HttpGet]
        public async Task<IActionResult> Orders([FromQuery] StaffOrderFilter filter, CancellationToken ct)
        {
            var scope = GetScope();
            if (scope == null) return Forbid();

            filter.Normalize();
            var isAdmin = scope.Role == RoleNames.Admin;

            var model = new StaffOrdersViewModel
            {
                Heading = scope.Role switch
                {
                    RoleNames.Florist => "Заказы на сборку",
                    RoleNames.Courier => "Доставки",
                    _ => "Все заказы"
                },
                Filter = filter,
                IsAdmin = isAdmin,
                Items = await _orders.GetOrdersAsync(scope, filter, ct),
                Stores = isAdmin
                    ? (await _stores.GetCitiesWithStoresAsync(ct)).SelectMany(c => c.Stores).ToList()
                    : new List<Store>()
            };
            return View(model);
        }

        /// <summary>Страница заказа.</summary>
        /// <param name="id">Номер заказа.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница заказа или 404.</returns>
        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken ct)
        {
            var scope = GetScope();
            if (scope == null) return Forbid();

            var model = await _orders.GetDetailsAsync(scope, id, ct);
            if (model == null) return NotFound();
            return View(model);
        }

        /// <summary>Меняет статус заказа.</summary>
        /// <param name="id">Номер заказа.</param>
        /// <param name="status">Новый статус.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход на страницу заказа.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, OrderStatus status, CancellationToken ct)
        {
            var scope = GetScope();
            if (scope == null) return Forbid();

            if (!ModelState.IsValid || !Enum.IsDefined(status))
            {
                TempData["FlashError"] = "Некорректный статус.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var result = await _orders.ChangeStatusAsync(scope, id, status, ct);
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>Загружает фото в фото-отчёт.</summary>
        /// <param name="id">Номер заказа.</param>
        /// <param name="photo">Файл изображения.</param>
        /// <param name="type">Тип фото.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход на страницу заказа.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadPhoto(int id, IFormFile? photo, PhotoType type, CancellationToken ct)
        {
            var scope = GetScope();
            if (scope == null) return Forbid();

            if (photo == null)
            {
                TempData["FlashError"] = "Выберите файл с фотографией.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var result = await _orders.AddPhotoAsync(scope, id, photo, type, ct);
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>Определяет роль и магазин сотрудника по данным входа.</summary>
        /// <returns>Область прав или null, если у флориста или курьера не задан магазин.</returns>
        private StaffScope? GetScope()
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return null;

            var role = User.IsInRole(RoleNames.Admin) ? RoleNames.Admin
                     : User.IsInRole(RoleNames.Florist) ? RoleNames.Florist
                     : RoleNames.Courier;

            if (role == RoleNames.Admin)
            {
                return new StaffScope(role, null, userId.Value);
            }

            var storeId = User.GetStoreId();
            return storeId.HasValue ? new StaffScope(role, storeId, userId.Value) : null;
        }
    }
}
