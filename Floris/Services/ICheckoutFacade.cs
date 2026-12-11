using Floris.Models;

namespace Floris.Services
{
    /// <summary>Данные формы оформления заказа, переданные в сервис.</summary>
    public class CheckoutRequest
    {
        /// <summary>Способ получения.</summary>
        public DeliveryMethod DeliveryMethod { get; set; }

        /// <summary>Адрес доставки (нужен только при доставке).</summary>
        public string? Address { get; set; }

        /// <summary>Идентификатор выбранного слота.</summary>
        public int SlotId { get; set; }

        /// <summary>Имя получателя.</summary>
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Телефон получателя.</summary>
        public string RecipientPhone { get; set; } = string.Empty;

        /// <summary>Способ оплаты.</summary>
        public PaymentMethod PaymentMethod { get; set; }

        /// <summary>Анонимный заказ.</summary>
        public bool IsAnonymous { get; set; }

        /// <summary>Комментарий клиента.</summary>
        public string? Comment { get; set; }
    }

    /// <summary>Результат оформления заказа.</summary>
    public class CheckoutResult
    {
        /// <summary>Оформлен ли заказ.</summary>
        public bool Succeeded { get; private init; }

        /// <summary>Номер созданного заказа.</summary>
        public int? OrderId { get; private init; }

        /// <summary>Сообщение об ошибке для пользователя.</summary>
        public string? Error { get; private init; }

        /// <summary>Создаёт успешный результат.</summary>
        /// <param name="orderId">Номер заказа.</param>
        /// <returns>Результат.</returns>
        public static CheckoutResult Ok(int orderId) => new() { Succeeded = true, OrderId = orderId };

        /// <summary>Создаёт результат с ошибкой.</summary>
        /// <param name="error">Текст ошибки.</param>
        /// <returns>Результат.</returns>
        public static CheckoutResult Fail(string error) => new() { Succeeded = false, Error = error };
    }

    /// <summary>
    /// Фасад оформления заказа (паттерн «Фасад»): скрывает за одним методом работу с корзиной, складом,
    /// слотами, адресами, оплатой и созданием заказа.
    /// </summary>
    public interface ICheckoutFacade
    {
        /// <summary>Оформляет заказ из текущей корзины.</summary>
        /// <param name="userId">Идентификатор клиента.</param>
        /// <param name="store">Выбранный магазин с загруженным городом.</param>
        /// <param name="request">Данные формы оформления.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат: номер заказа или сообщение об ошибке.</returns>
        Task<CheckoutResult> PlaceOrderAsync(int userId, Store store, CheckoutRequest request, CancellationToken ct = default);
    }
}
