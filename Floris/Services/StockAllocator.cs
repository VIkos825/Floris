namespace Floris.Services
{
    /// <summary>Партия на складе для расчёта: идентификатор записи, остаток, цена.</summary>
    /// <param name="InventoryId">Идентификатор записи склада.</param>
    /// <param name="Quantity">Остаток в партии.</param>
    /// <param name="Price">Цена за штуку в партии.</param>
    public sealed record StockBatch(int InventoryId, int Quantity, decimal Price);

    /// <summary>Часть заказа, взятая из одной партии.</summary>
    /// <param name="InventoryId">Идентификатор записи склада.</param>
    /// <param name="Quantity">Сколько штук взято.</param>
    /// <param name="Price">Цена за штуку.</param>
    public sealed record StockPart(int InventoryId, int Quantity, decimal Price);

    /// <summary>Итог распределения товара по партиям.</summary>
    public sealed class StockAllocation
    {
        /// <summary>Сколько штук запрошено.</summary>
        public int RequestedQuantity { get; init; }

        /// <summary>Сколько штук удалось найти на складе.</summary>
        public int AllocatedQuantity { get; init; }

        /// <summary>Части заказа по партиям.</summary>
        public IReadOnlyList<StockPart> Parts { get; init; } = new List<StockPart>();

        /// <summary>Хватило ли товара на весь запрос.</summary>
        public bool IsFull => AllocatedQuantity >= RequestedQuantity;

        /// <summary>Стоимость найденных штук.</summary>
        public decimal Total => Parts.Sum(p => p.Price * p.Quantity);
    }

    /// <summary>Распределяет заказанное количество по партиям склада, начиная с самой дешёвой (уценённой).</summary>
    public static class StockAllocator
    {
        /// <summary>Подбирает партии под запрошенное количество.</summary>
        /// <param name="batches">Партии товара в магазине.</param>
        /// <param name="quantity">Сколько штук нужно.</param>
        /// <returns>Результат распределения: части по партиям и признак «хватило».</returns>
        public static StockAllocation Allocate(IEnumerable<StockBatch> batches, int quantity)
        {
            var parts = new List<StockPart>();
            var remaining = Math.Max(quantity, 0);

            foreach (var batch in batches.Where(b => b.Quantity > 0).OrderBy(b => b.Price).ThenBy(b => b.InventoryId))
            {
                if (remaining == 0) break;

                var take = Math.Min(remaining, batch.Quantity);
                parts.Add(new StockPart(batch.InventoryId, take, batch.Price));
                remaining -= take;
            }

            return new StockAllocation
            {
                RequestedQuantity = Math.Max(quantity, 0),
                AllocatedQuantity = parts.Sum(p => p.Quantity),
                Parts = parts
            };
        }
    }
}
