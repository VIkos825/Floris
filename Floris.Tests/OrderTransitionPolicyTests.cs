using Floris.Models;
using Floris.Services.Orders;

namespace Floris.Tests;

/// <summary>Тесты прав ролей на смену статуса заказа (<see cref="OrderTransitionPolicy"/>).</summary>
public class OrderTransitionPolicyTests
{
    [Theory(DisplayName = "Права: курьер не может подтверждать, собирать и отменять заказы")]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Assembling)]
    [InlineData(OrderStatus.Ready)]
    [InlineData(OrderStatus.Cancelled)]
    public void Courier_CannotDoFloristWork(OrderStatus target)
    {
        Assert.False(OrderTransitionPolicy.IsAllowed(RoleNames.Courier, target, DeliveryMethod.Delivery));
    }

    [Theory(DisplayName = "Права: курьер берёт в путь и вручает заказ с доставкой")]
    [InlineData(OrderStatus.Delivering)]
    [InlineData(OrderStatus.Delivered)]
    public void Courier_CanDeliverOrders(OrderStatus target)
    {
        Assert.True(OrderTransitionPolicy.IsAllowed(RoleNames.Courier, target, DeliveryMethod.Delivery));
    }

    [Fact(DisplayName = "Права: курьер не работает с заказами на самовывоз")]
    public void Courier_CannotTouchPickupOrders()
    {
        Assert.False(OrderTransitionPolicy.IsAllowed(RoleNames.Courier, OrderStatus.Delivered, DeliveryMethod.Pickup));
    }

    [Theory(DisplayName = "Права: флорист подтверждает, собирает, отмечает готовность и отменяет")]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Assembling)]
    [InlineData(OrderStatus.Ready)]
    [InlineData(OrderStatus.Cancelled)]
    public void Florist_CanPrepareOrders(OrderStatus target)
    {
        Assert.True(OrderTransitionPolicy.IsAllowed(RoleNames.Florist, target, DeliveryMethod.Delivery));
    }

    [Fact(DisplayName = "Права: флорист не отправляет заказ в путь — это работа курьера")]
    public void Florist_CannotSendToDelivery()
    {
        Assert.False(OrderTransitionPolicy.IsAllowed(RoleNames.Florist, OrderStatus.Delivering, DeliveryMethod.Delivery));
    }

    [Theory(DisplayName = "Права: флорист выдаёт заказ как выполненный только при самовывозе")]
    [InlineData(DeliveryMethod.Pickup, true)]
    [InlineData(DeliveryMethod.Delivery, false)]
    public void Florist_CanCompleteOnlyPickup(DeliveryMethod method, bool expected)
    {
        Assert.Equal(expected, OrderTransitionPolicy.IsAllowed(RoleNames.Florist, OrderStatus.Delivered, method));
    }

    [Theory(DisplayName = "Права: администратору разрешены любые статусы")]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Delivering)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Admin_CanDoEverything(OrderStatus target)
    {
        Assert.True(OrderTransitionPolicy.IsAllowed(RoleNames.Admin, target, DeliveryMethod.Delivery));
    }

    [Theory(DisplayName = "Права: клиент и неизвестная роль менять статусы через панель не могут")]
    [InlineData(RoleNames.Client)]
    [InlineData("hacker")]
    public void OtherRoles_AreDenied(string role)
    {
        Assert.False(OrderTransitionPolicy.IsAllowed(role, OrderStatus.Confirmed, DeliveryMethod.Delivery));
    }
}
