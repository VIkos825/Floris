using Floris.Helpers;
using Floris.Models;
using Floris.Services;
using Floris.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Floris.Controllers
{
    /// <summary>Контроллер оформления заказа (только для вошедших пользователей).</summary>
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ICartService _cart;
        private readonly ISlotService _slots;
        private readonly ICheckoutFacade _checkout;
        private readonly IAccountService _accounts;
        private readonly IAddressService _addresses;
        private readonly IStoreSelectionService _selection;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="cart">Сервис корзины.</param>
        /// <param name="slots">Сервис слотов.</param>
        /// <param name="checkout">Фасад оформления заказа.</param>
        /// <param name="accounts">Сервис учётных записей.</param>
        /// <param name="addresses">Сервис адресов.</param>
        /// <param name="selection">Сервис выбора магазина.</param>
        public CheckoutController(ICartService cart, ISlotService slots, ICheckoutFacade checkout,
                                  IAccountService accounts, IAddressService addresses, IStoreSelectionService selection)
        {
            _cart = cart;
            _slots = slots;
            _checkout = checkout;
            _accounts = accounts;
            _addresses = addresses;
            _selection = selection;
        }

        /// <summary>Показывает форму оформления заказа.</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Форма оформления или переход в корзину.</returns>
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var store = await _selection.GetSelectedStoreAsync(ct);
            if (store == null)
            {
                return RedirectToAction("Select", "Store", new { returnUrl = Url.Action("Index", "Checkout") });
            }

            var cart = await _cart.GetCartAsync(store, ct);
            if (cart.Lines.Count == 0)
            {
                TempData["FlashError"] = "Корзина пуста.";
                return RedirectToAction("Index", "Cart");
            }
            if (!cart.CanCheckout)
            {
                TempData["FlashError"] = "Исправьте проблемы в корзине, чтобы оформить заказ.";
                return RedirectToAction("Index", "Cart");
            }

            var model = new CheckoutViewModel();
            var userId = User.GetUserId();
            var user = userId.HasValue ? await _accounts.GetByIdAsync(userId.Value, ct) : null;
            if (user != null)
            {
                model.RecipientName = string.Join(" ",
                    new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                model.RecipientPhone = user.Phone ?? string.Empty;
            }

            await FillAsync(model, store, cart, ct);
            model.SavedAddressId = model.SavedAddresses.FirstOrDefault(a => a.IsDefault)?.Id;
            return View(model);
        }

        /// <summary>Оформляет заказ.</summary>
        /// <param name="model">Данные формы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход на страницу заказа или форма с ошибками.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model, CancellationToken ct)
        {
            var store = await _selection.GetSelectedStoreAsync(ct);
            if (store == null)
            {
                return RedirectToAction("Select", "Store", new { returnUrl = Url.Action("Index", "Checkout") });
            }

            var cart = await _cart.GetCartAsync(store, ct);
            if (!cart.CanCheckout)
            {
                TempData["FlashError"] = "Корзина изменилась. Проверьте её и повторите оформление.";
                return RedirectToAction("Index", "Cart");
            }

            var userId = User.GetUserId();

            if (model.DeliveryMethod == DeliveryMethod.Delivery && model.SavedAddressId.HasValue && userId.HasValue)
            {
                var saved = await _addresses.GetAsync(userId.Value, model.SavedAddressId.Value, ct);
                if (saved == null)
                {
                    ModelState.AddModelError(nameof(model.SavedAddressId), "Выбранный адрес не найден");
                }
                else
                {
                    model.Address = saved.FullAddress;
                }
            }

            if (model.DeliveryMethod == DeliveryMethod.Delivery && string.IsNullOrWhiteSpace(model.Address))
            {
                ModelState.AddModelError(nameof(model.Address), "Укажите адрес доставки");
            }

            if (!ModelState.IsValid || !userId.HasValue)
            {
                await FillAsync(model, store, cart, ct);
                return View(model);
            }

            var result = await _checkout.PlaceOrderAsync(userId.Value, store, model.ToRequest(), ct);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Не удалось оформить заказ.");
                await FillAsync(model, store, cart, ct);
                return View(model);
            }

            TempData["FlashSuccess"] = $"Заказ №{result.OrderId} оформлен. Спасибо!";
            return RedirectToAction("Details", "Orders", new { id = result.OrderId });
        }

        /// <summary>Заполняет данные для показа формы: корзина и свободные слоты.</summary>
        /// <param name="model">Модель страницы.</param>
        /// <param name="store">Выбранный магазин.</param>
        /// <param name="cart">Корзина.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        private async Task FillAsync(CheckoutViewModel model, Store store, CartViewModel cart, CancellationToken ct)
        {
            model.Cart = cart;
            model.SlotDays = await _slots.GetAvailableSlotsAsync(store, ct);

            var userId = User.GetUserId();
            model.SavedAddresses = userId.HasValue
                ? await _addresses.GetUserAddressesAsync(userId.Value, ct)
                : new List<UserAddress>();
        }
    }
}
