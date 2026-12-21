using Floris.Models;
using Floris.Services;

namespace Floris.Tests;

/// <summary>Тесты определения статуса наличия товара (<see cref="StockStatusResolver"/>).</summary>
public class StockStatusResolverTests
{
    [Theory(DisplayName = "Наличие: статус определяется по остатку и признаку уценки")]
    [InlineData(0, false, StockStatus.OutOfStock)]
    [InlineData(0, true, StockStatus.OutOfStock)]
    [InlineData(1, false, StockStatus.Low)]
    [InlineData(5, false, StockStatus.Low)]           // 5 — ещё мало
    [InlineData(6, false, StockStatus.Available)]     // 6 — уже в наличии
    [InlineData(20, false, StockStatus.Available)]
    [InlineData(10, true, StockStatus.Markdown)]
    [InlineData(2, true, StockStatus.Markdown)]       // уценка важнее статуса
    public void Resolve_ReturnsExpectedStatus(int quantity, bool hasMarkdown, StockStatus expected)
    {
        var status = StockStatusResolver.Resolve(quantity, hasMarkdown);

        Assert.Equal(expected, status);
    }

    [Fact(DisplayName = "Наличие: отрицательный остаток считается отсутствием товара")]
    public void Resolve_NegativeQuantity_IsOutOfStock()
    {
        Assert.Equal(StockStatus.OutOfStock, StockStatusResolver.Resolve(-1, false));
    }
}
