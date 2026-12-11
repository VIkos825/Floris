using Floris.Helpers;
using Floris.Models;
using Floris.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Floris.Controllers
{
    /// <summary>Контроллер заказов пользователя.</summary>
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orders;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="orders">Сервис заказов.</param>
        public OrdersController(IOrderService orders)
        {
            _orders = orders;
        }

        /// <summary>Список заказов текущего пользователя.</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница «Мои заказы».</returns>
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            return View(await _orders.GetUserOrdersAsync(userId.Value, ct));
        }

        /// <summary>Страница заказа.</summary>
        /// <param name="id">Номер заказа.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница заказа или 404 (чужие заказы не раскрываются).</returns>
        public async Task<IActionResult> Details(int id, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            var model = await _orders.GetDetailsAsync(id, userId.Value, User.IsInRole(RoleNames.Admin), ct);
            if (model == null) return NotFound();

            return View(model);
        }

        /// <summary>Отменяет заказ клиента.</summary>
        /// <param name="id">Номер заказа.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход на страницу заказа.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            var result = await _orders.CancelByClientAsync(id, userId.Value, ct);
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
