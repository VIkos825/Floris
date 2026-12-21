using Floris.Data;
using Floris.Models;
using Floris.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="IAdminCatalogService"/> на Entity Framework Core.</summary>
    public class AdminCatalogService : IAdminCatalogService
    {
        private const int MaxStockReceipt = 500;

        private readonly FlorisDbContext _db;
        private readonly IImageStorage _images;
        private readonly ILogger<AdminCatalogService> _logger;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="images">Хранилище изображений.</param>
        /// <param name="logger">Журнал событий.</param>
        public AdminCatalogService(FlorisDbContext db, IImageStorage images, ILogger<AdminCatalogService> logger)
        {
            _db = db;
            _images = images;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<AdminProductListItem>> GetProductsAsync(CancellationToken ct = default)
        {
            return await _db.Products.AsNoTracking()
                .OrderBy(p => p.Category.Name).ThenBy(p => p.Name)
                .Select(p => new AdminProductListItem
                {
                    Id = p.Id,
                    Name = p.Name,
                    CategoryName = p.Category.Name,
                    Type = p.Type,
                    BasePrice = p.BasePrice,
                    IsAvailable = p.IsAvailable
                })
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<ProductFormViewModel?> GetProductFormAsync(int productId, CancellationToken ct = default)
        {
            var model = new ProductFormViewModel();
            if (productId > 0)
            {
                var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct);
                if (product == null) return null;

                model.Id = product.Id;
                model.Name = product.Name;
                model.Description = product.Description;
                model.CategoryId = product.CategoryId;
                model.Type = product.Type;
                model.BasePrice = (int)Math.Round(product.BasePrice);
                model.ShelfLifeDays = product.ShelfLifeDays;
                model.IsAvailable = product.IsAvailable;
                model.PhotoUrl = product.PhotoUrl;
            }

            await FillCategoriesAsync(model, ct);
            return model;
        }

        /// <inheritdoc />
        public async Task FillCategoriesAsync(ProductFormViewModel model, CancellationToken ct = default)
        {
            var all = await _db.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync(ct);
            var byId = all.ToDictionary(c => c.Id);

            // Для товаров подходят категории нижнего уровня (у которых нет подкатегорий).
            var parentIds = all.Where(c => c.ParentId.HasValue).Select(c => c.ParentId!.Value).ToHashSet();
            model.Categories = all
                .Where(c => !parentIds.Contains(c.Id))
                .Select(c => new CategoryOption(
                    c.Id,
                    c.ParentId.HasValue && byId.TryGetValue(c.ParentId.Value, out var parent) ? $"{parent.Name} / {c.Name}" : c.Name))
                .OrderBy(o => o.Name)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<OperationResult> SaveProductAsync(ProductFormViewModel model, IFormFile? photo, CancellationToken ct = default)
        {
            if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId, ct))
            {
                return OperationResult.Fail("Выбранная категория не существует.");
            }
            if (!Enum.IsDefined(model.Type))
            {
                return OperationResult.Fail("Некорректный тип товара.");
            }

            Product product;
            if (model.Id == 0)
            {
                product = new Product();
                _db.Products.Add(product);
            }
            else
            {
                var existing = await _db.Products.FirstOrDefaultAsync(p => p.Id == model.Id, ct);
                if (existing == null) return OperationResult.Fail("Товар не найден.");
                product = existing;
            }

            if (photo != null && photo.Length > 0)
            {
                var saved = await _images.SaveAsync(photo, "products", ct);
                if (!saved.Succeeded) return OperationResult.Fail(saved.Error ?? "Не удалось сохранить фото.");
                product.PhotoUrl = saved.Url;
            }

            product.Name = model.Name.Trim();
            product.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            product.CategoryId = model.CategoryId;
            product.Type = model.Type;
            product.BasePrice = model.BasePrice;
            product.ShelfLifeDays = model.ShelfLifeDays;
            product.IsAvailable = model.IsAvailable;

            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Администратор сохранил товар {ProductId} «{Name}»", product.Id, product.Name);
            return OperationResult.Ok("Товар сохранён.");
        }

        /// <inheritdoc />
        public async Task<OperationResult> SetAvailabilityAsync(int productId, bool isAvailable, CancellationToken ct = default)
        {
            var rows = await _db.Products.Where(p => p.Id == productId)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.IsAvailable, isAvailable), ct);

            return rows > 0
                ? OperationResult.Ok(isAvailable ? "Товар снова продаётся." : "Товар скрыт из каталога.")
                : OperationResult.Fail("Товар не найден.");
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<StockRowViewModel>> GetStockAsync(int storeId, CancellationToken ct = default)
        {
            return await _db.Products.AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new StockRowViewModel
                {
                    ProductId = p.Id,
                    Name = p.Name,
                    IsAvailable = p.IsAvailable,
                    Quantity = p.Inventory.Where(i => i.StoreId == storeId).Sum(i => i.Quantity)
                })
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<OperationResult> AddStockAsync(int storeId, int productId, int quantity, CancellationToken ct = default)
        {
            if (quantity < 1 || quantity > MaxStockReceipt)
            {
                return OperationResult.Fail($"Количество должно быть от 1 до {MaxStockReceipt}.");
            }
            if (!await _db.Stores.AnyAsync(s => s.Id == storeId, ct))
            {
                return OperationResult.Fail("Магазин не найден.");
            }

            var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct);
            if (product == null)
            {
                return OperationResult.Fail("Товар не найден.");
            }

            var now = DateTime.UtcNow;
            _db.Inventory.Add(new Inventory
            {
                StoreId = storeId,
                ProductId = productId,
                Quantity = quantity,
                CurrentPrice = product.BasePrice,
                ReceivedAt = now,
                ExpiresAt = now.AddDays(product.ShelfLifeDays),
                Status = StockStatus.Available
            });
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Поступление: магазин {StoreId}, товар {ProductId}, {Quantity} шт.", storeId, productId, quantity);
            return OperationResult.Ok($"Добавлено {quantity} шт.: {product.Name}.");
        }
    }
}
