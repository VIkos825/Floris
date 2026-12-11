namespace Floris.Services
{
    /// <summary>Позиция корзины: товар и количество. Цены в корзине не хранятся — они берутся из базы.</summary>
    /// <param name="ProductId">Идентификатор товара.</param>
    /// <param name="Quantity">Количество.</param>
    public sealed record CartEntry(int ProductId, int Quantity);

    /// <summary>Ограничения корзины.</summary>
    public static class CartLimits
    {
        /// <summary>Максимум штук одного товара.</summary>
        public const int MaxQuantityPerLine = 20;

        /// <summary>Максимум разных товаров в корзине.</summary>
        public const int MaxLines = 30;
    }

    /// <summary>Хранилище корзины (запоминает позиции между запросами).</summary>
    public interface ICartStorage
    {
        /// <summary>Читает корзину.</summary>
        /// <returns>Позиции корзины (пустой список, если корзина пуста).</returns>
        IReadOnlyList<CartEntry> Load();

        /// <summary>Сохраняет корзину.</summary>
        /// <param name="entries">Позиции корзины.</param>
        void Save(IEnumerable<CartEntry> entries);

        /// <summary>Очищает корзину.</summary>
        void Clear();
    }
}
