using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Товар из прошлого заказа, который можно положить в корзину снова.</summary>
    /// <param name="ProductId">Идентификатор товара.</param>
    /// <param name="Quantity">Количество.</param>
    public sealed record RepeatItem(int ProductId, int Quantity);

    /// <summary>Сервис заказов клиента: список, просмотр, отмена.</summary>
    public interface IOrderService
    {
        /// <summary>Возвращает заказы клиента, новые сверху.</summary>
        /// <param name="userId">Идентификатор клиента.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Список заказов.</returns>
        Task<IReadOnlyList<OrderListItemViewModel>> GetUserOrdersAsync(int userId, CancellationToken ct = default);

        /// <summary>Возвращает заказ для просмотра.</summary>
        /// <param name="orderId">Номер заказа.</param>
        /// <param name="userId">Идентификатор пользователя, который смотрит заказ.</param>
        /// <param name="isAdmin">Администратору доступны чужие заказы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Данные заказа или null, если заказа нет либо он чужой.</returns>
        Task<OrderDetailsViewModel?> GetDetailsAsync(int orderId, int userId, bool isAdmin, CancellationToken ct = default);

        /// <summary>Возвращает товары заказа для повторной покупки (позиции из конструктора пропускаются).</summary>
        /// <param name="orderId">Номер заказа.</param>
        /// <param name="userId">Идентификатор клиента (повторить можно только свой заказ).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Список товаров или null, если заказа нет либо он чужой.</returns>
        Task<IReadOnlyList<RepeatItem>?> GetRepeatItemsAsync(int orderId, int userId, CancellationToken ct = default);

        /// <summary>Отменяет заказ по просьбе клиента: возвращает товар на склад, освобождает слот, возвращает оплату.</summary>
        /// <param name="orderId">Номер заказа.</param>
        /// <param name="userId">Идентификатор клиента (отменить можно только свой заказ).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> CancelByClientAsync(int orderId, int userId, CancellationToken ct = default);
    }
}
