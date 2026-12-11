using Floris.Models;

namespace Floris.Services.Orders
{
    /// <summary>
    /// Контекст паттерна «Состояние»: хранит текущее состояние заказа и делегирует ему решения.
    /// Вместо больших условий «если статус такой-то, то…» поведение определяют классы состояний.
    /// </summary>
    public class OrderWorkflow
    {
        private IOrderState _state;
        private readonly DeliveryMethod _method;

        /// <summary>Создаёт рабочий процесс для заказа в заданном статусе.</summary>
        /// <param name="current">Текущий статус заказа.</param>
        /// <param name="method">Способ получения заказа.</param>
        public OrderWorkflow(OrderStatus current, DeliveryMethod method)
        {
            _state = OrderStateFactory.Create(current);
            _method = method;
        }

        /// <summary>Текущий статус.</summary>
        public OrderStatus Status => _state.Status;

        /// <summary>Может ли клиент отменить заказ в текущем статусе.</summary>
        public bool CanClientCancel => _state.CanClientCancel;

        /// <summary>Статусы, в которые можно перейти из текущего.</summary>
        public IReadOnlyList<OrderStatus> NextStatuses => _state.GetNextStatuses(_method);

        /// <summary>Проверяет, допустим ли переход.</summary>
        /// <param name="next">Желаемый статус.</param>
        /// <returns>true, если переход разрешён.</returns>
        public bool CanMoveTo(OrderStatus next) => NextStatuses.Contains(next);

        /// <summary>Переводит заказ в новый статус.</summary>
        /// <param name="next">Желаемый статус.</param>
        /// <exception cref="InvalidOrderTransitionException">Переход из текущего статуса недопустим.</exception>
        public void MoveTo(OrderStatus next)
        {
            if (!CanMoveTo(next))
            {
                throw new InvalidOrderTransitionException(Status, next);
            }
            _state = OrderStateFactory.Create(next);
        }
    }
}
