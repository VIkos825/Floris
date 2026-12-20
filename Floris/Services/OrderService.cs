using Floris.Data;
using Floris.Models;
using Floris.Services.Orders;
using Floris.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="IOrderService"/> на Entity Framework Core.</summary>
    public class OrderService : IOrderService
    {
        private readonly FlorisDbContext _db;
        private readonly ISlotService _slots;
        private readonly ILogger<OrderService> _logger;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="slots">Сервис слотов.</param>
        /// <param name="logger">Журнал событий.</param>
        public OrderService(FlorisDbContext db, ISlotService slots, ILogger<OrderService> logger)
        {
            _db = db;
            _slots = slots;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<OrderListItemViewModel>> GetUserOrdersAsync(int userId, CancellationToken ct = default)
        {
            return await _db.Orders.AsNoTracking()
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new OrderListItemViewModel
                {
                    Id = o.Id,
                    CreatedAt = o.CreatedAt,
                    Status = o.Status,
                    TotalAmount = o.TotalAmount,
                    StoreName = o.Store.Name,
                    ItemsCount = o.Items.Sum(i => i.Quantity)
                })
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<OrderDetailsViewModel?> GetDetailsAsync(int orderId, int userId, bool isAdmin, CancellationToken ct = default)
        {
            var order = await _db.Orders.AsNoTracking().AsSplitQuery()
                .Include(o => o.Store)
                .Include(o => o.DeliveryAddress)
                .Include(o => o.DeliverySlot)
                .Include(o => o.Payments)
                .Include(o => o.Photos)
                .Include(o => o.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null || (order.UserId != userId && !isAdmin))
            {
                return null;
            }

            var payment = order.Payments.OrderByDescending(p => p.Id).FirstOrDefault();
            var workflow = new OrderWorkflow(order.Status, order.DeliveryMethod);
            var slot = order.DeliverySlot;

            return new OrderDetailsViewModel
            {
                Id = order.Id,
                CreatedAt = order.CreatedAt,
                Status = order.Status,
                StoreName = order.Store.Name,
                StoreAddress = order.Store.Address,
                DeliveryMethod = order.DeliveryMethod,
                DeliveryAddress = order.DeliveryAddress?.FullAddress,
                SlotText = $"{slot.SlotDate:dd.MM.yyyy}, {slot.TimeFrom:hh\\:mm}–{slot.TimeTo:hh\\:mm}",
                RecipientName = order.RecipientName,
                RecipientPhone = order.RecipientPhone,
                IsAnonymous = order.IsAnonymous,
                Comment = order.CustomerComment,
                Items = order.Items.Select(i => new OrderItemViewModel
                {
                    Name = i.Product?.Name ?? "Букет из конструктора",
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList(),
                DeliveryCost = order.DeliveryCost,
                TotalAmount = order.TotalAmount,
                PaymentMethod = payment?.Method,
                PaymentStatus = payment?.Status,
                CanCancel = order.UserId == userId && workflow.CanClientCancel && workflow.CanMoveTo(OrderStatus.Cancelled),
                IsOwner = order.UserId == userId,
                Photos = order.Photos.OrderBy(p => p.Id)
                    .Select(p => new OrderPhotoViewModel { Url = p.Url, Type = p.Type }).ToList()
            };
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<RepeatItem>?> GetRepeatItemsAsync(int orderId, int userId, CancellationToken ct = default)
        {
            if (!await _db.Orders.AnyAsync(o => o.Id == orderId && o.UserId == userId, ct))
            {
                return null;
            }

            return await _db.OrderItems.AsNoTracking()
                .Where(i => i.OrderId == orderId && i.ProductId != null)
                .GroupBy(i => i.ProductId!.Value)
                .Select(g => new RepeatItem(g.Key, g.Sum(i => i.Quantity)))
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<OperationResult> CancelByClientAsync(int orderId, int userId, CancellationToken ct = default)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            var order = await _db.Orders
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, ct);
            if (order == null)
            {
                return OperationResult.Fail("Заказ не найден.");
            }

            var workflow = new OrderWorkflow(order.Status, order.DeliveryMethod);
            if (!workflow.CanClientCancel || !workflow.CanMoveTo(OrderStatus.Cancelled))
            {
                return OperationResult.Fail("Этот заказ уже нельзя отменить. Свяжитесь с магазином.");
            }

            workflow.MoveTo(OrderStatus.Cancelled);
            order.Status = workflow.Status;

            await RestoreStockAsync(order, ct);
            await _slots.ReleaseAsync(order.DeliverySlotId, ct);

            foreach (var payment in order.Payments.Where(p => p.Status == PaymentStatus.Success))
            {
                payment.Status = PaymentStatus.Refunded;
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            _logger.LogInformation("Клиент {UserId} отменил заказ {OrderId}", userId, orderId);
            return OperationResult.Ok("Заказ отменён.");
        }

        /// <summary>Возвращает товары отменённого заказа на склад магазина.</summary>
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
