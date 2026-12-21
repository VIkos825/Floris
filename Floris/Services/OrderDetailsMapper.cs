using Floris.Models;
using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Преобразует заказ из базы в модель страницы заказа (общая для клиента и сотрудников).</summary>
    public static class OrderDetailsMapper
    {
        /// <summary>Создаёт модель страницы заказа.</summary>
        /// <param name="order">Заказ с загруженными магазином, адресом, слотом, платежами, фото и товарами.</param>
        /// <param name="isOwner">Смотрит ли заказ его владелец.</param>
        /// <param name="canCancel">Показывать ли кнопку отмены.</param>
        /// <returns>Модель страницы.</returns>
        public static OrderDetailsViewModel ToViewModel(Order order, bool isOwner, bool canCancel)
        {
            var payment = order.Payments.OrderByDescending(p => p.Id).FirstOrDefault();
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
                CanCancel = canCancel,
                IsOwner = isOwner,
                Photos = order.Photos.OrderBy(p => p.Id)
                    .Select(p => new OrderPhotoViewModel { Url = p.Url, Type = p.Type }).ToList()
            };
        }
    }
}
