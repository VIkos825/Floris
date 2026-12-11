using Floris.Data;
using Floris.Models;
using Floris.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="ICartService"/>: корзина в <see cref="ICartStorage"/>, цены и наличие из базы.</summary>
    public class CartService : ICartService
    {
        private readonly FlorisDbContext _db;
        private readonly ICartStorage _storage;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="storage">Хранилище корзины.</param>
        public CartService(FlorisDbContext db, ICartStorage storage)
        {
            _db = db;
            _storage = storage;
        }

        /// <inheritdoc />
        public async Task<CartViewModel> GetCartAsync(Store store, CancellationToken ct = default)
        {
            var entries = _storage.Load();
            var cart = new CartViewModel { Store = store };
            if (entries.Count == 0) return cart;

            var ids = entries.Select(e => e.ProductId).ToList();
            var products = await _db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);
            var batches = await _db.Inventory.AsNoTracking()
                .Where(i => i.StoreId == store.Id && ids.Contains(i.ProductId) && i.Quantity > 0)
                .ToListAsync(ct);

            foreach (var entry in entries)
            {
                if (!products.TryGetValue(entry.ProductId, out var product) || !product.IsAvailable)
                {
                    cart.Lines.Add(new CartLineViewModel
                    {
                        ProductId = entry.ProductId,
                        Name = "Товар недоступен",
                        Quantity = entry.Quantity,
                        Problem = "Товар больше не продаётся. Удалите его из корзины."
                    });
                    continue;
                }

                var stock = batches.Where(b => b.ProductId == entry.ProductId)
                                   .Select(b => new StockBatch(b.Id, b.Quantity, b.CurrentPrice))
                                   .ToList();
                var allocation = StockAllocator.Allocate(stock, entry.Quantity);

                var line = new CartLineViewModel
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    PhotoUrl = product.PhotoUrl,
                    Quantity = entry.Quantity,
                    InStock = stock.Sum(s => s.Quantity),
                    LineTotal = allocation.Total,
                    UnitPrice = allocation.AllocatedQuantity > 0
                        ? Math.Round(allocation.Total / allocation.AllocatedQuantity, 0)
                        : product.BasePrice
                };

                if (line.InStock == 0)
                {
                    line.Problem = "Нет в наличии в этом магазине.";
                }
                else if (!allocation.IsFull)
                {
                    line.Problem = $"В наличии только {line.InStock} шт. Уменьшите количество.";
                }
                cart.Lines.Add(line);
            }

            return cart;
        }

        /// <inheritdoc />
        public async Task<OperationResult> AddAsync(Store store, int productId, int quantity, CancellationToken ct = default)
        {
            if (quantity < 1) quantity = 1;

            var stock = await GetStockAsync(store.Id, productId, ct);
            if (stock == null) return OperationResult.Fail("Товар не найден.");
            if (stock <= 0) return OperationResult.Fail("Этого товара сейчас нет в наличии.");

            var entries = _storage.Load().ToList();
            var index = entries.FindIndex(e => e.ProductId == productId);
            var current = index >= 0 ? entries[index].Quantity : 0;

            if (index < 0 && entries.Count >= CartLimits.MaxLines)
            {
                return OperationResult.Fail("В корзине слишком много разных товаров.");
            }

            var limit = Math.Min(stock.Value, CartLimits.MaxQuantityPerLine);
            var desired = Math.Min(current + quantity, limit);
            if (desired <= current)
            {
                return OperationResult.Fail($"Больше добавить нельзя: доступно {limit} шт.");
            }

            if (index >= 0) entries[index] = new CartEntry(productId, desired);
            else entries.Add(new CartEntry(productId, desired));
            _storage.Save(entries);

            return OperationResult.Ok(desired < current + quantity
                ? $"Добавлено, но не больше {limit} шт. (столько доступно)."
                : "Товар добавлен в корзину.");
        }

        /// <inheritdoc />
        public async Task<OperationResult> SetQuantityAsync(Store store, int productId, int quantity, CancellationToken ct = default)
        {
            if (quantity <= 0)
            {
                Remove(productId);
                return OperationResult.Ok();
            }

            var entries = _storage.Load().ToList();
            var index = entries.FindIndex(e => e.ProductId == productId);
            if (index < 0) return OperationResult.Fail("Товара нет в корзине.");

            var stock = await GetStockAsync(store.Id, productId, ct) ?? 0;
            var limit = Math.Min(stock, CartLimits.MaxQuantityPerLine);
            var newQuantity = Math.Min(quantity, Math.Max(limit, 1));

            entries[index] = new CartEntry(productId, newQuantity);
            _storage.Save(entries);

            return newQuantity < quantity
                ? OperationResult.Fail($"Больше нельзя: доступно {limit} шт.")
                : OperationResult.Ok();
        }

        /// <inheritdoc />
        public void Remove(int productId)
        {
            _storage.Save(_storage.Load().Where(e => e.ProductId != productId));
        }

        /// <inheritdoc />
        public void Clear()
        {
            _storage.Clear();
        }

        /// <inheritdoc />
        public int GetItemsCount()
        {
            return _storage.Load().Sum(e => e.Quantity);
        }

        /// <summary>Возвращает остаток товара в магазине или null, если товара нет либо он снят с продажи.</summary>
        /// <param name="storeId">Идентификатор магазина.</param>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Остаток или null.</returns>
        private async Task<int?> GetStockAsync(int storeId, int productId, CancellationToken ct)
        {
            var exists = await _db.Products.AnyAsync(p => p.Id == productId && p.IsAvailable, ct);
            if (!exists) return null;

            return await _db.Inventory
                .Where(i => i.StoreId == storeId && i.ProductId == productId)
                .SumAsync(i => i.Quantity, ct);
        }
    }
}
