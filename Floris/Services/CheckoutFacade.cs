using Floris.Data;
using Floris.Models;
using Floris.Services.Payments;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="ICheckoutFacade"/>. Все шаги выполняются в одной транзакции: либо заказ создан целиком, либо ничего не изменилось.</summary>
    public class CheckoutFacade : ICheckoutFacade
    {
        private const int MaxCommentLength = 500;
        private const int MaxAddressLength = 300;

        private readonly FlorisDbContext _db;
        private readonly ICartStorage _cart;
        private readonly ISlotService _slots;
        private readonly IPaymentGateway _payments;
        private readonly ILogger<CheckoutFacade> _logger;

        /// <summary>Создаёт фасад.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="cart">Хранилище корзины.</param>
        /// <param name="slots">Сервис слотов.</param>
        /// <param name="payments">Платёжный шлюз.</param>
        /// <param name="logger">Журнал событий.</param>
        public CheckoutFacade(FlorisDbContext db, ICartStorage cart, ISlotService slots,
                              IPaymentGateway payments, ILogger<CheckoutFacade> logger)
        {
            _db = db;
            _cart = cart;
            _slots = slots;
            _payments = payments;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<CheckoutResult> PlaceOrderAsync(int userId, Store store, CheckoutRequest request,
                                                          CancellationToken ct = default)
        {
            var entries = _cart.Load();
            if (entries.Count == 0)
            {
                return CheckoutResult.Fail("Корзина пуста.");
            }

            var problem = ValidateRequest(request);
            if (problem != null)
            {
                return CheckoutResult.Fail(problem);
            }

            var slot = await _slots.GetBookableSlotAsync(store, request.SlotId, ct);
            if (slot == null)
            {
                return CheckoutResult.Fail("Выбранное время недоступно. Выберите другое.");
            }

            // Если где-то ниже мы вернём ошибку, не вызвав Commit, транзакция откатится при выходе из метода.
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                // 1. Подбор товара по партиям склада.
                var productIds = entries.Select(e => e.ProductId).ToList();
                var products = await _db.Products.AsNoTracking()
                    .Where(p => productIds.Contains(p.Id) && p.IsAvailable)
                    .ToDictionaryAsync(p => p.Id, ct);
                var batches = await _db.Inventory.AsNoTracking()
                    .Where(i => i.StoreId == store.Id && productIds.Contains(i.ProductId) && i.Quantity > 0)
                    .ToListAsync(ct);

                var items = new List<OrderItem>();
                var parts = new List<StockPart>();
                foreach (var entry in entries)
                {
                    if (!products.TryGetValue(entry.ProductId, out var product))
                    {
                        return CheckoutResult.Fail("В корзине есть товар, который больше не продаётся.");
                    }

                    var stock = batches.Where(b => b.ProductId == entry.ProductId)
                                       .Select(b => new StockBatch(b.Id, b.Quantity, b.CurrentPrice));
                    var allocation = StockAllocator.Allocate(stock, entry.Quantity);
                    if (!allocation.IsFull)
                    {
                        return CheckoutResult.Fail(
                            $"«{product.Name}»: в наличии только {allocation.AllocatedQuantity} шт. Измените количество в корзине.");
                    }

                    foreach (var part in allocation.Parts)
                    {
                        items.Add(new OrderItem { ProductId = entry.ProductId, Quantity = part.Quantity, UnitPrice = part.Price });
                        parts.Add(part);
                    }
                }

                // 2. Списание со склада. Условие «Quantity >= нужного» защищает от одновременной покупки последних штук.
                foreach (var part in parts)
                {
                    var need = part.Quantity;
                    var rows = await _db.Inventory
                        .Where(i => i.Id == part.InventoryId && i.Quantity >= need)
                        .ExecuteUpdateAsync(set => set.SetProperty(i => i.Quantity, i => i.Quantity - need), ct);
                    if (rows == 0)
                    {
                        return CheckoutResult.Fail("Некоторые товары только что закончились. Проверьте корзину.");
                    }
                }

                // 3. Бронирование слота.
                if (!await _slots.TryBookAsync(slot.Id, ct))
                {
                    return CheckoutResult.Fail("В выбранное время не осталось мест. Выберите другое.");
                }

                // 4. Суммы.
                var subtotal = items.Sum(i => i.UnitPrice * i.Quantity);
                var deliveryCost = DeliveryCostCalculator.Calculate(
                    request.DeliveryMethod, subtotal, store.DeliveryFlatRate, store.FreeDeliveryAbove, slot.Surcharge);
                var total = subtotal + deliveryCost;

                // 5. Адрес доставки.
                int? addressId = null;
                if (request.DeliveryMethod == DeliveryMethod.Delivery)
                {
                    var address = await EnsureAddressAsync(userId, request.Address!.Trim(), ct);
                    addressId = address.Id;
                }

                // 6. Заказ и платёж.
                var order = new Order
                {
                    UserId = userId,
                    StoreId = store.Id,
                    DeliveryMethod = request.DeliveryMethod,
                    DeliveryAddressId = addressId,
                    DeliverySlotId = slot.Id,
                    RecipientName = request.RecipientName.Trim(),
                    RecipientPhone = request.RecipientPhone.Trim(),
                    Status = OrderStatus.New,
                    DeliveryCost = deliveryCost,
                    TotalAmount = total,
                    IsAnonymous = request.IsAnonymous,
                    CustomerComment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
                    Items = items
                };

                var payment = new Payment { Method = request.PaymentMethod, Amount = total, Status = PaymentStatus.Pending };
                if (request.PaymentMethod != PaymentMethod.Cash)
                {
                    var charge = await _payments.ChargeAsync(
                        new PaymentGatewayRequest(total, request.PaymentMethod, Guid.NewGuid().ToString("N")), ct);
                    if (!charge.Succeeded)
                    {
                        return CheckoutResult.Fail(charge.Error ?? "Оплата не прошла. Попробуйте другой способ.");
                    }
                    payment.Status = PaymentStatus.Success;
                    payment.TransactionId = charge.TransactionId;
                    payment.PaidAt = DateTime.UtcNow;
                }
                order.Payments.Add(payment);

                _db.Orders.Add(order);
                await _db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);

                _cart.Clear();
                _logger.LogInformation("Оформлен заказ {OrderId} на сумму {Total} (клиент {UserId}, магазин {StoreId})",
                    order.Id, total, userId, store.Id);
                return CheckoutResult.Ok(order.Id);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Ошибка оформления заказа (клиент {UserId}, магазин {StoreId})", userId, store.Id);
                return CheckoutResult.Fail("Не удалось оформить заказ. Попробуйте ещё раз.");
            }
        }

        /// <summary>Проверяет данные запроса (защита на случай обхода проверок формы).</summary>
        /// <param name="request">Данные формы.</param>
        /// <returns>Текст ошибки или null, если всё в порядке.</returns>
        private static string? ValidateRequest(CheckoutRequest request)
        {
            if (!Enum.IsDefined(request.DeliveryMethod) || !Enum.IsDefined(request.PaymentMethod))
                return "Некорректные параметры заказа.";
            if (string.IsNullOrWhiteSpace(request.RecipientName) || string.IsNullOrWhiteSpace(request.RecipientPhone))
                return "Укажите имя и телефон получателя.";
            if (request.DeliveryMethod == DeliveryMethod.Delivery
                && (string.IsNullOrWhiteSpace(request.Address) || request.Address.Length > MaxAddressLength))
                return "Укажите адрес доставки.";
            if (request.Comment != null && request.Comment.Length > MaxCommentLength)
                return "Комментарий слишком длинный.";
            return null;
        }

        /// <summary>Находит сохранённый адрес пользователя или создаёт новый.</summary>
        /// <param name="userId">Идентификатор клиента.</param>
        /// <param name="fullAddress">Адрес.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Адрес пользователя.</returns>
        private async Task<UserAddress> EnsureAddressAsync(int userId, string fullAddress, CancellationToken ct)
        {
            var existing = await _db.UserAddresses
                .FirstOrDefaultAsync(a => a.UserId == userId && a.FullAddress == fullAddress, ct);
            if (existing != null) return existing;

            var hasAny = await _db.UserAddresses.AnyAsync(a => a.UserId == userId, ct);
            var created = new UserAddress
            {
                UserId = userId,
                Title = "Адрес доставки",
                FullAddress = fullAddress,
                IsDefault = !hasAny
            };
            _db.UserAddresses.Add(created);
            await _db.SaveChangesAsync(ct);
            return created;
        }
    }
}
