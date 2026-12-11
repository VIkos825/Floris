using Floris.Models;

namespace Floris.Services.Orders
{
    /// <summary>Состояние «Новый»: можно подтвердить или отменить.</summary>
    public sealed class NewState : IOrderState
    {
        /// <inheritdoc />
        public OrderStatus Status => OrderStatus.New;

        /// <inheritdoc />
        public bool CanClientCancel => true;

        /// <inheritdoc />
        public IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method) =>
            new[] { OrderStatus.Confirmed, OrderStatus.Cancelled };
    }

    /// <summary>Состояние «Подтверждён»: можно начать сборку или отменить.</summary>
    public sealed class ConfirmedState : IOrderState
    {
        /// <inheritdoc />
        public OrderStatus Status => OrderStatus.Confirmed;

        /// <inheritdoc />
        public bool CanClientCancel => true;

        /// <inheritdoc />
        public IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method) =>
            new[] { OrderStatus.Assembling, OrderStatus.Cancelled };
    }

    /// <summary>Состояние «Собирается»: клиент уже не может отменить, сотрудник может.</summary>
    public sealed class AssemblingState : IOrderState
    {
        /// <inheritdoc />
        public OrderStatus Status => OrderStatus.Assembling;

        /// <inheritdoc />
        public bool CanClientCancel => false;

        /// <inheritdoc />
        public IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method) =>
            new[] { OrderStatus.Ready, OrderStatus.Cancelled };
    }

    /// <summary>Состояние «Готов»: при доставке следует передача курьеру, при самовывозе — выдача.</summary>
    public sealed class ReadyState : IOrderState
    {
        /// <inheritdoc />
        public OrderStatus Status => OrderStatus.Ready;

        /// <inheritdoc />
        public bool CanClientCancel => false;

        /// <inheritdoc />
        public IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method) =>
            method == DeliveryMethod.Delivery
                ? new[] { OrderStatus.Delivering, OrderStatus.Cancelled }
                : new[] { OrderStatus.Delivered, OrderStatus.Cancelled };
    }

    /// <summary>Состояние «В пути»: курьер везёт заказ.</summary>
    public sealed class DeliveringState : IOrderState
    {
        /// <inheritdoc />
        public OrderStatus Status => OrderStatus.Delivering;

        /// <inheritdoc />
        public bool CanClientCancel => false;

        /// <inheritdoc />
        public IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method) =>
            new[] { OrderStatus.Delivered };
    }

    /// <summary>Конечное состояние «Выполнен».</summary>
    public sealed class DeliveredState : IOrderState
    {
        /// <inheritdoc />
        public OrderStatus Status => OrderStatus.Delivered;

        /// <inheritdoc />
        public bool CanClientCancel => false;

        /// <inheritdoc />
        public IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method) =>
            Array.Empty<OrderStatus>();
    }

    /// <summary>Конечное состояние «Отменён».</summary>
    public sealed class CancelledState : IOrderState
    {
        /// <inheritdoc />
        public OrderStatus Status => OrderStatus.Cancelled;

        /// <inheritdoc />
        public bool CanClientCancel => false;

        /// <inheritdoc />
        public IReadOnlyList<OrderStatus> GetNextStatuses(DeliveryMethod method) =>
            Array.Empty<OrderStatus>();
    }
}
