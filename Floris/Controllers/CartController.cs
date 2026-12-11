using Floris.Services;
using Microsoft.AspNetCore.Mvc;

namespace Floris.Controllers
{
    /// <summary>Контроллер корзины.</summary>
    public class CartController : Controller
    {
        private readonly ICartService _cart;
        private readonly IStoreSelectionService _selection;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="cart">Сервис корзины.</param>
        /// <param name="selection">Сервис выбора магазина.</param>
        public CartController(ICartService cart, IStoreSelectionService selection)
        {
            _cart = cart;
            _selection = selection;
        }

        /// <summary>Страница корзины.</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Корзина или переход к выбору магазина.</returns>
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var store = await _selection.GetSelectedStoreAsync(ct);
            if (store == null)
            {
                return RedirectToAction("Select", "Store", new { returnUrl = Url.Action("Index", "Cart") });
            }
            return View(await _cart.GetCartAsync(store, ct));
        }

        /// <summary>Добавляет товар в корзину.</summary>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="quantity">Количество.</param>
        /// <param name="returnUrl">Страница, на которую вернуться.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход обратно на страницу товара или в корзину.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity, string? returnUrl, CancellationToken ct)
        {
            var store = await _selection.GetSelectedStoreAsync(ct);
            if (store == null)
            {
                return RedirectToAction("Select", "Store", new { returnUrl });
            }

            var result = await _cart.AddAsync(store, productId, quantity, ct);
            SetFlash(result);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Меняет количество товара в корзине.</summary>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="quantity">Новое количество (0 — удалить).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход в корзину.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int productId, int quantity, CancellationToken ct)
        {
            var store = await _selection.GetSelectedStoreAsync(ct);
            if (store == null)
            {
                return RedirectToAction("Select", "Store");
            }

            var result = await _cart.SetQuantityAsync(store, productId, quantity, ct);
            if (!result.Succeeded) SetFlash(result);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Удаляет товар из корзины.</summary>
        /// <param name="productId">Идентификатор товара.</param>
        /// <returns>Переход в корзину.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            _cart.Remove(productId);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Очищает корзину.</summary>
        /// <returns>Переход в корзину.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            _cart.Clear();
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Сохраняет сообщение для показа на следующей странице.</summary>
        /// <param name="result">Результат операции.</param>
        private void SetFlash(OperationResult result)
        {
            if (string.IsNullOrEmpty(result.Message)) return;
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
        }
    }
}
