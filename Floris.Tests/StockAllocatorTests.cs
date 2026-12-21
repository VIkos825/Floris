using Floris.Services;

namespace Floris.Tests;

/// <summary>
/// Тесты распределения товара по партиям склада (<see cref="StockAllocator"/>).
/// Эта логика определяет, из какой партии и по какой цене продаётся товар.
/// </summary>
public class StockAllocatorTests
{
    [Fact(DisplayName = "Склад: хватает одной партии — берём из неё")]
    public void Allocate_OneBatchIsEnough_TakesFromIt()
    {
        // Arrange: одна партия на 10 штук по 100 ₽
        var batches = new[] { new StockBatch(InventoryId: 1, Quantity: 10, Price: 100m) };

        // Act: просим 3 штуки
        var result = StockAllocator.Allocate(batches, 3);

        // Assert
        Assert.True(result.IsFull);
        Assert.Equal(3, result.AllocatedQuantity);
        Assert.Equal(300m, result.Total);
        var part = Assert.Single(result.Parts);
        Assert.Equal(1, part.InventoryId);
    }

    [Fact(DisplayName = "Склад: сначала берём из самой дешёвой (уценённой) партии")]
    public void Allocate_TwoBatches_TakesCheaperFirst()
    {
        var batches = new[]
        {
            new StockBatch(1, 5, 200m),
            new StockBatch(2, 5, 140m)
        };

        var result = StockAllocator.Allocate(batches, 3);

        var part = Assert.Single(result.Parts);
        Assert.Equal(2, part.InventoryId);
        Assert.Equal(420m, result.Total);
    }

    [Fact(DisplayName = "Склад: заказ больше одной партии — делится между партиями")]
    public void Allocate_MoreThanOneBatch_SplitsAcrossBatches()
    {
        var batches = new[]
        {
            new StockBatch(1, 2, 70m),
            new StockBatch(2, 10, 100m)
        };

        var result = StockAllocator.Allocate(batches, 5);

        Assert.True(result.IsFull);
        Assert.Equal(2, result.Parts.Count);
        Assert.Equal(2, result.Parts[0].Quantity);   // 2 шт. по 70
        Assert.Equal(3, result.Parts[1].Quantity);   // 3 шт. по 100
        Assert.Equal(2 * 70m + 3 * 100m, result.Total);
    }

    [Fact(DisplayName = "Склад: товара не хватает — IsFull = false, берём сколько есть")]
    public void Allocate_NotEnoughStock_ReturnsPartialResult()
    {
        var batches = new[] { new StockBatch(1, 2, 100m) };

        var result = StockAllocator.Allocate(batches, 5);

        Assert.False(result.IsFull);
        Assert.Equal(5, result.RequestedQuantity);
        Assert.Equal(2, result.AllocatedQuantity);
    }

    [Fact(DisplayName = "Склад: пустые партии пропускаются")]
    public void Allocate_EmptyBatch_IsSkipped()
    {
        var batches = new[]
        {
            new StockBatch(1, 0, 50m),
            new StockBatch(2, 5, 100m)
        };

        var result = StockAllocator.Allocate(batches, 2);

        var part = Assert.Single(result.Parts);
        Assert.Equal(2, part.InventoryId);
    }

    [Theory(DisplayName = "Склад: запрос 0 или отрицательного количества ничего не берёт")]
    [InlineData(0)]
    [InlineData(-3)]
    public void Allocate_NonPositiveQuantity_TakesNothing(int quantity)
    {
        var batches = new[] { new StockBatch(1, 10, 100m) };

        var result = StockAllocator.Allocate(batches, quantity);

        Assert.Empty(result.Parts);
        Assert.Equal(0m, result.Total);
    }
}
