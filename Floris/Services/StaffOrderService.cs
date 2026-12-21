using Floris.Data;
using Floris.Helpers;
using Floris.Models;
using Floris.Services.Orders;
using Floris.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="IStaffOrderService"/> на Entity Framework Core.</summary>
    public class StaffOrderService : IStaffOrderService
    {
        private const int MaxPhotosPerOrder = 10;

        private static readonly OrderStatus[] ActiveStatuses =
            { OrderStatus.New, OrderStatus.Confirmed, OrderStatus.Assembling, OrderStatus.Ready, OrderStatus.Delivering };

        private readonly FlorisDbContext _db;
        private readonly IOrderCancellationService _cancellation;
        private readonly IImageStorage _images;
        private readonly ILogger<StaffOrderService> _logger;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="cancellation">Сервис последствий отмены заказа.</param>
        /// <param name="images">Хранилище изображений.</param>
        /// <param name="logger">Журнал событий.</param>
        public StaffOrderService(FlorisDbContext db, IOrderCancellationService cancellation,
                                 IImageStorage images, ILogger<StaffOrderService> logger)
        {
            _db = db;
            _cancellation = cancellation;
            _images = images;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<StaffOrderListItem>> GetOrdersAsync(
            StaffScope scope, StaffOrderFilter filter, CancellationToken ct = default)
        {
            var query = ApplyScope(_db.Orders.AsNoTracking(), scope);

            // Администратор может выбрать магазин в фильтре; флорист и курьер ограничены своим магазином.
            if (scope.StoreId == null && filter.StoreId.HasValue)
            {
                query = query.Where(o => o.StoreId == filter.StoreId.Value);
            }

            var isActive = filter.Tab != "done";
            if (scope.Role == RoleNames.Courier)
            {
                // У курьера «в работе» — только готовые к выдаче и в пути; «выполненные» — вручённые.
                query = isActive
                    ? query.Where(o => o.Status == OrderStatus.Ready || o.Status == OrderStatus.Delivering)
                    : query.Where(o => o.Status == OrderStatus.Delivered);
            }
            else
            {
                query = isActive
                    ? query.Where(o => ActiveStatuses.Contains(o.Status))
                    : query.Where(o => o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Cancelled);
            }

            var ordered = isActive
                ? query.OrderBy(o => o.DeliverySlot.SlotDate).ThenBy(o => o.DeliverySlot.TimeFrom).ThenBy(o => o.Id)
                : query.OrderByDescending(o => o.CreatedAt);

            return await ordered
                .Take(200)
                .Select(o => new StaffOrderListItem
                {
                    Id = o.Id,
                    Status = o.Status,
                    StoreName = o.Store.Name,
                    SlotDate = o.DeliverySlot.SlotDate,
                    TimeFrom = o.DeliverySlot.TimeFrom,
                    TimeTo = o.DeliverySlot.TimeTo,
                    DeliveryMethod = o.DeliveryMethod,
                    RecipientName = o.RecipientName,
                    RecipientPhone = o.RecipientPhone,
                    Address = o.DeliveryAddress != null ? o.DeliveryAddress.FullAddress : null,
                    TotalAmount = o.TotalAmount,
                    ItemsCount = o.Items.Sum(i => i.Quantity)
                })
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<StaffOrderDetailsViewModel?> GetDetailsAsync(StaffScope scope, int orderId, CancellationToken ct = default)
        {
            var order = await ApplyScope(_db.Orders.AsNoTracking().AsSplitQuery(), scope)
                .Include(o => o.Store)
                .Include(o => o.User)
                .Include(o => o.DeliveryAddress)
                .Include(o => o.DeliverySlot)
                .Include(o => o.Payments)
                .Include(o => o.Photos)
                .Include(o => o.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);
            if (order == null) return null;

            var workflow = new OrderWorkflow(order.Status, order.DeliveryMethod);
            var customerName = string.Join(" ",
                new[] { order.User.FirstName, order.User.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));

            return new StaffOrderDetailsViewModel
            {
                Order = OrderDetailsMapper.ToViewModel(order, isOwner: false, canCancel: false),
                CustomerName = string.IsNullOrEmpty(customerName) ? "—" : customerName,
                CustomerEmail = order.User.Email,
                CustomerPhone = order.User.Phone,
                AvailableStatuses = workflow.NextStatuses
                    .Where(s => OrderTransitionPolicy.IsAllowed(scope.Role, s, order.DeliveryMethod)).ToList(),
                CanUploadPhoto = CanUploadPhotos(scope.Role) && order.Status is not (OrderStatus.New or OrderStatus.Cancelled)
            };
        }

        /// <inheritdoc />
        public async Task<OperationResult> ChangeStatusAsync(StaffScope scope, int orderId, OrderStatus target,
                                                             CancellationToken ct = default)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            var order = await ApplyScope(_db.Orders, scope)
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);
            if (order == null)
            {
                return OperationResult.Fail("Заказ не найден.");
            }

            if (!OrderTransitionPolicy.IsAllowed(scope.Role, target, order.DeliveryMethod))
            {
                return OperationResult.Fail("Для вашей роли это действие недоступно.");
            }

            var workflow = new OrderWorkflow(order.Status, order.DeliveryMethod);
            if (!workflow.CanMoveTo(target))
            {
                return OperationResult.Fail(
                    $"Из статуса «{order.Status.ToDisplayName()}» нельзя перейти в «{target.ToDisplayName()}».");
            }

            var previous = order.Status;
            workflow.MoveTo(target);
            order.Status = workflow.Status;

            if (target == OrderStatus.Cancelled)
            {
                await _cancellation.ApplyAsync(order, ct);
            }
            else if (target == OrderStatus.Delivered)
            {
                // Оплата наличными принимается при получении заказа.
                foreach (var payment in order.Payments.Where(p => p.Method == PaymentMethod.Cash && p.Status == PaymentStatus.Pending))
                {
                    payment.Status = PaymentStatus.Success;
                    payment.PaidAt = DateTime.UtcNow;
                }
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            _logger.LogInformation("Сотрудник {UserId} ({Role}) перевёл заказ {OrderId}: {From} -> {To}",
                scope.UserId, scope.Role, orderId, previous, target);
            return OperationResult.Ok($"Заказ №{orderId}: статус «{target.ToDisplayName()}».");
        }

        /// <inheritdoc />
        public async Task<OperationResult> AddPhotoAsync(StaffScope scope, int orderId, IFormFile file, PhotoType type,
                                                         CancellationToken ct = default)
        {
            if (!CanUploadPhotos(scope.Role))
            {
                return OperationResult.Fail("Для вашей роли загрузка фото недоступна.");
            }

            var order = await ApplyScope(_db.Orders, scope).FirstOrDefaultAsync(o => o.Id == orderId, ct);
            if (order == null)
            {
                return OperationResult.Fail("Заказ не найден.");
            }
            if (order.Status is OrderStatus.New or OrderStatus.Cancelled)
            {
                return OperationResult.Fail("Фото можно добавить после подтверждения заказа.");
            }
            if (!Enum.IsDefined(type))
            {
                return OperationResult.Fail("Некорректный тип фото.");
            }
            if (await _db.PhotoReports.CountAsync(p => p.OrderId == orderId, ct) >= MaxPhotosPerOrder)
            {
                return OperationResult.Fail($"К заказу можно добавить не более {MaxPhotosPerOrder} фото.");
            }

            var saved = await _images.SaveAsync(file, $"orders/{orderId}", ct);
            if (!saved.Succeeded)
            {
                return OperationResult.Fail(saved.Error ?? "Не удалось сохранить фото.");
            }

            _db.PhotoReports.Add(new PhotoReport
            {
                OrderId = orderId,
                Url = saved.Url!,
                Type = type,
                UploadedByUserId = scope.UserId
            });
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Сотрудник {UserId} добавил фото к заказу {OrderId}", scope.UserId, orderId);
            return OperationResult.Ok("Фото добавлено.");
        }

        /// <summary>Ограничивает запрос заказами, доступными сотруднику: свой магазин, а курьеру — только доставка.</summary>
        /// <param name="query">Исходный запрос.</param>
        /// <param name="scope">Кто запрашивает.</param>
        /// <returns>Ограниченный запрос.</returns>
        private static IQueryable<Order> ApplyScope(IQueryable<Order> query, StaffScope scope)
        {
            if (scope.StoreId.HasValue)
            {
                var storeId = scope.StoreId.Value;
                query = query.Where(o => o.StoreId == storeId);
            }
            if (scope.Role == RoleNames.Courier)
            {
                query = query.Where(o => o.DeliveryMethod == DeliveryMethod.Delivery);
            }
            return query;
        }

        /// <summary>Загружать фото могут флорист и администратор.</summary>
        /// <param name="role">Имя роли.</param>
        /// <returns>true, если загрузка разрешена.</returns>
        private static bool CanUploadPhotos(string role) => role is RoleNames.Florist or RoleNames.Admin;
    }
}
