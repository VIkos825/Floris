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
        private readonly IOrderCancellationService _cancellation;
        private readonly ILogger<OrderService> _logger;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="cancellation">Сервис последствий отмены заказа.</param>
        /// <param name="logger">Журнал событий.</param>
        public OrderService(FlorisDbContext db, IOrderCancellationService cancellation, ILogger<OrderService> logger)
        {
            _db = db;
            _cancellation = cancellation;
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

            var workflow = new OrderWorkflow(order.Status, order.DeliveryMethod);
            var isOwner = order.UserId == userId;
            var canCancel = isOwner && workflow.CanClientCancel && workflow.CanMoveTo(OrderStatus.Cancelled);
            return OrderDetailsMapper.ToViewModel(order, isOwner, canCancel);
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

            await _cancellation.ApplyAsync(order, ct);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            _logger.LogInformation("Клиент {UserId} отменил заказ {OrderId}", userId, orderId);
            return OperationResult.Ok("Заказ отменён.");
        }
    }
}
