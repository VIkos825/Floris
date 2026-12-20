using Floris.Models;

namespace Floris.ViewModels
{
    /// <summary>Строка списка «Мои заказы».</summary>
    public class OrderListItemViewModel
    {
        /// <summary>Номер заказа.</summary>
        public int Id { get; set; }

        /// <summary>Дата создания (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Статус.</summary>
        public OrderStatus Status { get; set; }

        /// <summary>Сумма заказа.</summary>
        public decimal TotalAmount { get; set; }

        /// <summary>Название магазина.</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Сколько штук в заказе.</summary>
        public int ItemsCount { get; set; }
    }

    /// <summary>Позиция заказа на странице заказа.</summary>
    public class OrderItemViewModel
    {
        /// <summary>Название товара.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Количество.</summary>
        public int Quantity { get; set; }

        /// <summary>Цена за штуку на момент заказа.</summary>
        public decimal UnitPrice { get; set; }

        /// <summary>Стоимость позиции.</summary>
        public decimal Total => UnitPrice * Quantity;
    }

    /// <summary>Фотография из фото-отчёта флориста.</summary>
    public class OrderPhotoViewModel
    {
        /// <summary>Адрес изображения.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Тип фото для подписи.</summary>
        public PhotoType Type { get; set; }
    }

    /// <summary>Данные страницы заказа.</summary>
    public class OrderDetailsViewModel
    {
        /// <summary>Номер заказа.</summary>
        public int Id { get; set; }

        /// <summary>Дата создания (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Статус.</summary>
        public OrderStatus Status { get; set; }

        /// <summary>Название магазина.</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Адрес магазина.</summary>
        public string StoreAddress { get; set; } = string.Empty;

        /// <summary>Способ получения.</summary>
        public DeliveryMethod DeliveryMethod { get; set; }

        /// <summary>Адрес доставки (null при самовывозе).</summary>
        public string? DeliveryAddress { get; set; }

        /// <summary>Дата и время доставки или самовывоза.</summary>
        public string SlotText { get; set; } = string.Empty;

        /// <summary>Имя получателя.</summary>
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Телефон получателя.</summary>
        public string RecipientPhone { get; set; } = string.Empty;

        /// <summary>Анонимный заказ.</summary>
        public bool IsAnonymous { get; set; }

        /// <summary>Комментарий клиента.</summary>
        public string? Comment { get; set; }

        /// <summary>Позиции заказа.</summary>
        public List<OrderItemViewModel> Items { get; set; } = new();

        /// <summary>Стоимость доставки.</summary>
        public decimal DeliveryCost { get; set; }

        /// <summary>Итоговая сумма.</summary>
        public decimal TotalAmount { get; set; }

        /// <summary>Способ оплаты.</summary>
        public PaymentMethod? PaymentMethod { get; set; }

        /// <summary>Статус оплаты.</summary>
        public PaymentStatus? PaymentStatus { get; set; }

        /// <summary>Может ли клиент отменить заказ сейчас.</summary>
        public bool CanCancel { get; set; }

        /// <summary>Просматривает ли заказ его владелец (а не администратор).</summary>
        public bool IsOwner { get; set; }

        /// <summary>Фото-отчёт флориста (пусто, пока фото не загружены).</summary>
        public List<OrderPhotoViewModel> Photos { get; set; } = new();
    }
}
