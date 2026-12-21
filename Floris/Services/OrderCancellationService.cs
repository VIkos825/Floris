using Floris.Data;
using Floris.Models;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="IOrderCancellationService"/>.</summary>
    public class OrderCancellationService : IOrderCancellationService
    {
        private readonly FlorisDbContext _db;
        private readonly ISlotService _slots;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="slots">Сервис слотов.</param>
        public OrderCancellationService(FlorisDbContext db, ISlotService slots)
        {
            _db = db;
            _slots = slots;
        }

        /// <inheritdoc />
        public async Task ApplyAsync(Order order, CancellationToken ct = default)
        {
            await RestoreStockAsync(order, ct);
            await _slots.ReleaseAsync(order.DeliverySlotId, ct);

            foreach (var payment in order.Payments.Where(p => p.Status == PaymentStatus.Success))
            {
                payment.Status = PaymentStatus.Refunded;
            }
        }

        /// <summary>Возвращает товары заказа на склад магазина.</summary>
        /// <param name="order">Заказ с загруженными позициями.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        private async Task RestoreStockAsync(Order order, CancellationToken ct)
        {
            foreach (var item in order.Items.Where(i => i.ProductId.HasValue))
            {
                var productId = item.ProductId!.Value;
                var batches = await _db.Inventory
                    .Where(i => i.StoreId == order.StoreId && i.ProductId == productId)
                    .ToListAsync(ct);

                // Сначала ищем партию с той же ценой, иначе берём самую свежую.
                var target = batches.FirstOrDefault(b => b.CurrentPrice == item.UnitPrice)
                             ?? batches.OrderByDescending(b => b.ReceivedAt).FirstOrDefault();

                if (target != null)
                {
                    target.Quantity += item.Quantity;
                }
                else
                {
                    _db.Inventory.Add(new Inventory
                    {
                        ProductId = productId,
                        StoreId = order.StoreId,
                        Quantity = item.Quantity,
                        CurrentPrice = item.UnitPrice,
                        ReceivedAt = DateTime.UtcNow,
                        ExpiresAt = DateTime.UtcNow.AddDays(3),
                        Status = StockStatus.Available
                    });
                }
            }
        }
    }
}
