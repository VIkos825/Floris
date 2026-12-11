using Floris.Services;
using Microsoft.AspNetCore.Mvc;

namespace Floris.ViewComponents
{
    /// <summary>Кнопка «Корзина (N)» в шапке сайта.</summary>
    public class CartSummaryViewComponent : ViewComponent
    {
        private readonly ICartService _cart;

        /// <summary>Создаёт компонент.</summary>
        /// <param name="cart">Сервис корзины.</param>
        public CartSummaryViewComponent(ICartService cart)
        {
            _cart = cart;
        }

        /// <summary>Готовит данные для отображения.</summary>
        /// <returns>Представление кнопки корзины.</returns>
        public IViewComponentResult Invoke()
        {
            return View(_cart.GetItemsCount());
        }
    }
}
