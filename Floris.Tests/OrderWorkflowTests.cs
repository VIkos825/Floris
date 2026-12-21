using Floris.Models;
using Floris.Services.Orders;

namespace Floris.Tests;

/// <summary>Тесты статусов заказа — паттерн «Состояние» (<see cref="OrderWorkflow"/>).</summary>
public class OrderWorkflowTests
{
    [Fact(DisplayName = "Статусы: новый заказ можно подтвердить")]
    public void New_CanBeConfirmed()
    {
        var workflow = new OrderWorkflow(OrderStatus.New, DeliveryMethod.Delivery);

        workflow.MoveTo(OrderStatus.Confirmed);

        Assert.Equal(OrderStatus.Confirmed, workflow.Status);
    }

    [Fact(DisplayName = "Статусы: нельзя перескочить из «Новый» сразу в «Выполнен»")]
    public void New_CannotJumpToDelivered()
    {
        var workflow = new OrderWorkflow(OrderStatus.New, DeliveryMethod.Delivery);

        var error = Assert.Throws<InvalidOrderTransitionException>(() => workflow.MoveTo(OrderStatus.Delivered));

        Assert.Equal(OrderStatus.New, error.From);
        Assert.Equal(OrderStatus.Delivered, error.To);
        Assert.Equal(OrderStatus.New, workflow.Status);
    }

    [Fact(DisplayName = "Статусы: полный путь заказа с доставкой")]
    public void Delivery_FullHappyPath()
    {
        var workflow = new OrderWorkflow(OrderStatus.New, DeliveryMethod.Delivery);

        foreach (var next in new[]
                 {
                     OrderStatus.Confirmed, OrderStatus.Assembling, OrderStatus.Ready,
                     OrderStatus.Delivering, OrderStatus.Delivered
                 })
        {
            workflow.MoveTo(next);
        }

        Assert.Equal(OrderStatus.Delivered, workflow.Status);
    }

    [Fact(DisplayName = "Статусы: при самовывозе после «Готов» сразу «Выполнен», курьер не нужен")]
    public void Pickup_SkipsDelivering()
    {
        var workflow = new OrderWorkflow(OrderStatus.Ready, DeliveryMethod.Pickup);

        Assert.True(workflow.CanMoveTo(OrderStatus.Delivered));
        Assert.False(workflow.CanMoveTo(OrderStatus.Delivering));
    }

    [Fact(DisplayName = "Статусы: при доставке после «Готов» заказ нельзя сразу выдать, нужен курьер")]
    public void Delivery_ReadyGoesThroughCourier()
    {
        var workflow = new OrderWorkflow(OrderStatus.Ready, DeliveryMethod.Delivery);

        Assert.True(workflow.CanMoveTo(OrderStatus.Delivering));
        Assert.False(workflow.CanMoveTo(OrderStatus.Delivered));
    }

    [Theory(DisplayName = "Статусы: «Выполнен» и «Отменён» — конечные, дальше пути нет")]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void FinalStates_HaveNoNextStatuses(OrderStatus status)
    {
        var workflow = new OrderWorkflow(status, DeliveryMethod.Delivery);

        Assert.Empty(workflow.NextStatuses);
    }

    [Theory(DisplayName = "Статусы: клиент может отменить заказ только пока он «Новый» или «Подтверждён»")]
    [InlineData(OrderStatus.New, true)]
    [InlineData(OrderStatus.Confirmed, true)]
    [InlineData(OrderStatus.Assembling, false)]
    [InlineData(OrderStatus.Ready, false)]
    [InlineData(OrderStatus.Delivering, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void ClientCanCancel_OnlyInEarlyStatuses(OrderStatus status, bool expected)
    {
        var workflow = new OrderWorkflow(status, DeliveryMethod.Delivery);

        Assert.Equal(expected, workflow.CanClientCancel);
    }

    [Fact(DisplayName = "Статусы: отменённый заказ нельзя вернуть в работу")]
    public void Cancelled_CannotBeReopened()
    {
        var workflow = new OrderWorkflow(OrderStatus.Cancelled, DeliveryMethod.Delivery);

        Assert.Throws<InvalidOrderTransitionException>(() => workflow.MoveTo(OrderStatus.Confirmed));
    }
}
