using Floris.Models;

namespace Floris.Helpers
{
    /// <summary>Русские названия и CSS-классы для перечислений заказа.</summary>
    public static class DisplayExtensions
    {
        /// <summary>Название статуса заказа.</summary>
        /// <param name="status">Статус заказа.</param>
        /// <returns>Текст для показа пользователю.</returns>
        public static string ToDisplayName(this OrderStatus status) => status switch
        {
            OrderStatus.New => "Новый",
            OrderStatus.Confirmed => "Подтверждён",
            OrderStatus.Assembling => "Собирается",
            OrderStatus.Ready => "Готов",
            OrderStatus.Delivering => "В пути",
            OrderStatus.Delivered => "Выполнен",
            OrderStatus.Cancelled => "Отменён",
            _ => status.ToString()
        };

        /// <summary>CSS-класс значка статуса заказа.</summary>
        /// <param name="status">Статус заказа.</param>
        /// <returns>Имя CSS-класса.</returns>
        public static string ToCssClass(this OrderStatus status) => status switch
        {
            OrderStatus.New => "status-new",
            OrderStatus.Confirmed or OrderStatus.Assembling => "status-progress",
            OrderStatus.Ready or OrderStatus.Delivering => "status-ready",
            OrderStatus.Delivered => "status-done",
            OrderStatus.Cancelled => "status-cancelled",
            _ => string.Empty
        };

        /// <summary>Текст кнопки, переводящей заказ в этот статус.</summary>
        /// <param name="status">Новый статус.</param>
        /// <returns>Подпись кнопки.</returns>
        public static string ToActionText(this OrderStatus status) => status switch
        {
            OrderStatus.Confirmed => "Подтвердить заказ",
            OrderStatus.Assembling => "Начать сборку",
            OrderStatus.Ready => "Заказ собран",
            OrderStatus.Delivering => "Взять в доставку",
            OrderStatus.Delivered => "Отметить выполненным",
            OrderStatus.Cancelled => "Отменить заказ",
            _ => status.ToDisplayName()
        };

        /// <summary>Название типа товара.</summary>
        /// <param name="type">Тип товара.</param>
        /// <returns>Текст для показа пользователю.</returns>
        public static string ToDisplayName(this ProductType type) => type switch
        {
            ProductType.Flower => "Цветок",
            ProductType.Bouquet => "Букет",
            ProductType.Accessory => "Аксессуар",
            _ => type.ToString()
        };

        /// <summary>Название способа получения.</summary>
        /// <param name="method">Способ получения.</param>
        /// <returns>Текст для показа пользователю.</returns>
        public static string ToDisplayName(this DeliveryMethod method) => method switch
        {
            DeliveryMethod.Delivery => "Доставка курьером",
            DeliveryMethod.Pickup => "Самовывоз",
            _ => method.ToString()
        };

        /// <summary>Название способа оплаты.</summary>
        /// <param name="method">Способ оплаты.</param>
        /// <returns>Текст для показа пользователю.</returns>
        public static string ToDisplayName(this PaymentMethod method) => method switch
        {
            PaymentMethod.Card => "Банковская карта",
            PaymentMethod.Sbp => "СБП",
            PaymentMethod.Cash => "Наличными при получении",
            _ => method.ToString()
        };

        /// <summary>Название типа фотографии.</summary>
        /// <param name="type">Тип фотографии.</param>
        /// <returns>Текст для подписи.</returns>
        public static string ToDisplayName(this PhotoType type) => type switch
        {
            PhotoType.Final => "Готовый букет",
            PhotoType.Detail => "Детали",
            PhotoType.Packaging => "Упаковка",
            _ => type.ToString()
        };

        /// <summary>Название статуса платежа.</summary>
        /// <param name="status">Статус платежа.</param>
        /// <returns>Текст для показа пользователю.</returns>
        public static string ToDisplayName(this PaymentStatus status) => status switch
        {
            PaymentStatus.Pending => "Ожидает оплаты",
            PaymentStatus.Success => "Оплачен",
            PaymentStatus.Failed => "Не оплачен",
            PaymentStatus.Refunded => "Возвращён",
            _ => status.ToString()
        };
    }
}
