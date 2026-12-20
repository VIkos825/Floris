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
        private readonly ICartService _cart;
        private readonly IStoreSelectionService _selection;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="orders">Сервис заказов.</param>
        /// <param name="cart">Сервис корзины.</param>
        /// <param name="selection">Сервис выбора магазина.</param>
        public OrdersController(IOrderService orders, ICartService cart, IStoreSelectionService selection)
        {
            _orders = orders;
            _cart = cart;
            _selection = selection;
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

        /// <summary>Кладёт товары прошлого заказа в корзину (по ценам и наличию выбранного магазина).</summary>
        /// <param name="id">Номер заказа.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход в корзину.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Repeat(int id, CancellationToken ct)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue) return Challenge();

            var store = await _selection.GetSelectedStoreAsync(ct);
            if (store == null)
            {
                return RedirectToAction("Select", "Store", new { returnUrl = Url.Action(nameof(Details), new { id }) });
            }

            var items = await _orders.GetRepeatItemsAsync(id, userId.Value, ct);
            if (items == null) return NotFound();
            if (items.Count == 0)
            {
                TempData["FlashError"] = "В этом заказе нет товаров каталога, повторить нечего.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var added = 0;
            var skipped = 0;
            foreach (var item in items)
            {
                var result = await _cart.AddAsync(store, item.ProductId, item.Quantity, ct);
                if (result.Succeeded) added++; else skipped++;
            }

            TempData[added > 0 ? "FlashSuccess" : "FlashError"] = skipped == 0
                ? $"Товары заказа добавлены в корзину (позиций: {added})."
                : $"В корзину добавлено позиций: {added}. Недоступно в этом магазине: {skipped}.";
            return RedirectToAction("Index", "Cart");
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
