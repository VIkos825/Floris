using Floris.Models;
using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Сервис корзины: добавление, изменение, расчёт по ценам и остаткам магазина.</summary>
    public interface ICartService
    {
        /// <summary>Строит корзину с актуальными ценами и наличием магазина.</summary>
        /// <param name="store">Выбранный магазин.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Модель корзины.</returns>
        Task<CartViewModel> GetCartAsync(Store store, CancellationToken ct = default);

        /// <summary>Добавляет товар в корзину с проверкой наличия.</summary>
        /// <param name="store">Выбранный магазин.</param>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="quantity">Сколько штук добавить.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> AddAsync(Store store, int productId, int quantity, CancellationToken ct = default);

        /// <summary>Устанавливает количество товара (0 и меньше — удаляет позицию).</summary>
        /// <param name="store">Выбранный магазин.</param>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="quantity">Новое количество.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> SetQuantityAsync(Store store, int productId, int quantity, CancellationToken ct = default);

        /// <summary>Удаляет позицию из корзины.</summary>
        /// <param name="productId">Идентификатор товара.</param>
        void Remove(int productId);

        /// <summary>Очищает корзину.</summary>
        void Clear();

        /// <summary>Возвращает общее количество штук в корзине (без обращения к базе).</summary>
        /// <returns>Количество штук.</returns>
        int GetItemsCount();
    }
}
