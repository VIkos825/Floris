using Floris.Models;
using Floris.Services;

namespace Floris.Tests;

/// <summary>Тесты расчёта стоимости доставки (<see cref="DeliveryCostCalculator"/>).</summary>
public class DeliveryCostCalculatorTests
{
    private const decimal FlatRate = 300m;
    private const decimal FreeAbove = 3000m;

    [Theory(DisplayName = "Доставка: бесплатна от порога, ниже — фиксированная ставка")]
    [InlineData(500, 300)]
    [InlineData(2999, 300)]
    [InlineData(3000, 0)]
    [InlineData(8000, 0)]
    public void Delivery_CostDependsOnSubtotal(int subtotal, int expectedCost)
    {
        var cost = DeliveryCostCalculator.Calculate(DeliveryMethod.Delivery, subtotal, FlatRate, FreeAbove, 0m);

        Assert.Equal((decimal)expectedCost, cost);
    }

    [Fact(DisplayName = "Доставка: наценка вечернего слота добавляется к стоимости")]
    public void Delivery_SlotSurchargeIsAdded()
    {
        var cost = DeliveryCostCalculator.Calculate(DeliveryMethod.Delivery, 1000m, FlatRate, FreeAbove, 100m);

        Assert.Equal(400m, cost);
    }

    [Fact(DisplayName = "Доставка: бесплатная доставка не отменяет наценку слота")]
    public void Delivery_FreeDeliveryStillPaysSurcharge()
    {
        var cost = DeliveryCostCalculator.Calculate(DeliveryMethod.Delivery, 5000m, FlatRate, FreeAbove, 100m);

        Assert.Equal(100m, cost);
    }

    [Theory(DisplayName = "Самовывоз всегда бесплатный, даже с наценкой слота")]
    [InlineData(500)]
    [InlineData(5000)]
    public void Pickup_IsAlwaysFree(int subtotal)
    {
        var cost = DeliveryCostCalculator.Calculate(DeliveryMethod.Pickup, subtotal, FlatRate, FreeAbove, 100m);

        Assert.Equal(0m, cost);
    }
}
