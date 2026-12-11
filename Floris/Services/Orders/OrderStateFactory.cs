using Floris.Models;

namespace Floris.Services.Orders
{
    /// <summary>Создаёт объект состояния по статусу заказа.</summary>
    public static class OrderStateFactory
    {
        /// <summary>Возвращает состояние, соответствующее статусу.</summary>
        /// <param name="status">Статус заказа.</param>
        /// <returns>Объект состояния.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный статус.</exception>
        public static IOrderState Create(OrderStatus status) => status switch
        {
            OrderStatus.New => new NewState(),
            OrderStatus.Confirmed => new ConfirmedState(),
            OrderStatus.Assembling => new AssemblingState(),
            OrderStatus.Ready => new ReadyState(),
            OrderStatus.Delivering => new DeliveringState(),
            OrderStatus.Delivered => new DeliveredState(),
            OrderStatus.Cancelled => new CancelledState(),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Неизвестный статус заказа.")
        };
    }
}
