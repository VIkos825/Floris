using Floris.Models;

namespace Floris.ViewModels
{
    /// <summary>Строка корзины с ценой и наличием в выбранном магазине.</summary>
    public class CartLineViewModel
    {
        /// <summary>Идентификатор товара.</summary>
        public int ProductId { get; set; }

        /// <summary>Название товара.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Адрес фотографии (null — заглушка).</summary>
        public string? PhotoUrl { get; set; }

        /// <summary>Сколько штук в корзине.</summary>
        public int Quantity { get; set; }

        /// <summary>Сколько штук в наличии в магазине.</summary>
        public int InStock { get; set; }

        /// <summary>Средняя цена за штуку (партии могут различаться из-за уценки).</summary>
        public decimal UnitPrice { get; set; }

        /// <summary>Стоимость строки.</summary>
        public decimal LineTotal { get; set; }

        /// <summary>Проблема со строкой (нет в наличии и т. п.) или null, если всё в порядке.</summary>
        public string? Problem { get; set; }
    }

    /// <summary>Содержимое корзины для страницы.</summary>
    public class CartViewModel
    {
        /// <summary>Магазин, по ценам и остаткам которого рассчитана корзина.</summary>
        public Store Store { get; set; } = null!;

        /// <summary>Строки корзины.</summary>
        public List<CartLineViewModel> Lines { get; set; } = new();

        /// <summary>Сумма товаров (без доставки).</summary>
        public decimal Subtotal => Lines.Where(l => l.Problem == null).Sum(l => l.LineTotal);

        /// <summary>Общее количество штук.</summary>
        public int ItemsCount => Lines.Sum(l => l.Quantity);

        /// <summary>Можно ли оформлять заказ: корзина не пуста и нет проблемных строк.</summary>
        public bool CanCheckout => Lines.Count > 0 && Lines.All(l => l.Problem == null);
    }
}
