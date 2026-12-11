using Floris.Models;

namespace Floris.Services.Orders
{
    /// <summary>
    /// Состояние заказа (паттерн «Состояние»). Каждый статус — отдельный класс,
    /// который сам знает, в какие статусы можно перейти и можно ли отменить заказ.
    /// </summary>
    public interface IOrderState
    {
        /// <summary>Статус, который описывает это состояние.</summary>
        OrderStatus Status { get; }

        /// <summary>Может ли клиент сам отменить заказ в этом состоянии.</summary>
        bool CanClientCancel { get; }

        /// <summary>Возвращает статусы, в которые можно перейти из этого состояния.</summary>
        /// <param name="method">Способ получения (при самовывозе курьер не нужен).</param>
        /// <returns>Допустимые следующие статусы.</returns>
        IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method);
    }
}
