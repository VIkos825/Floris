using Floris.Models;

namespace Floris.Services
{
    /// <summary>Общие действия при отмене заказа: возврат товара на склад, освобождение слота, возврат оплаты.</summary>
    public interface IOrderCancellationService
    {
        /// <summary>
        /// Выполняет последствия отмены. Вызывается внутри транзакции; сохранение изменений (SaveChanges) выполняет вызывающий код.
        /// </summary>
        /// <param name="order">Заказ с загруженными позициями и платежами.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        Task ApplyAsync(Order order, CancellationToken ct = default);
    }
}
