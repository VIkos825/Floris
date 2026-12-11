using Floris.Models;

namespace Floris.Services.Orders
{
    /// <summary>Попытка перевести заказ в статус, недоступный из текущего.</summary>
    public class InvalidOrderTransitionException : InvalidOperationException
    {
        /// <summary>Создаёт исключение.</summary>
        /// <param name="from">Текущий статус.</param>
        /// <param name="to">Запрошенный статус.</param>
        public InvalidOrderTransitionException(OrderStatus from, OrderStatus to)
            : base($"Нельзя перевести заказ из статуса «{from}» в статус «{to}».")
        {
            From = from;
            To = to;
        }

        /// <summary>Текущий статус.</summary>
        public OrderStatus From { get; }

        /// <summary>Запрошенный статус.</summary>
        public OrderStatus To { get; }
    }
}
