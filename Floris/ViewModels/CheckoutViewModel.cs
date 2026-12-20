using System.ComponentModel.DataAnnotations;
using Floris.Models;
using Floris.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Floris.ViewModels
{
    /// <summary>Данные страницы оформления заказа (поля формы и данные для показа).</summary>
    public class CheckoutViewModel
    {
        /// <summary>Способ получения.</summary>
        [Display(Name = "Способ получения")]
        public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Delivery;

        /// <summary>Идентификатор выбранного сохранённого адреса (null — адрес вводится вручную).</summary>
        [Display(Name = "Сохранённые адреса")]
        public int? SavedAddressId { get; set; }

        /// <summary>Адрес доставки (обязателен только при доставке — проверяется в контроллере).</summary>
        [StringLength(300, ErrorMessage = "Не более 300 символов")]
        [Display(Name = "Адрес доставки")]
        public string? Address { get; set; }

        /// <summary>Выбранный слот.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "Выберите дату и время")]
        public int SlotId { get; set; }

        /// <summary>Имя получателя.</summary>
        [Required(ErrorMessage = "Введите имя получателя")]
        [StringLength(100, ErrorMessage = "Не более 100 символов")]
        [Display(Name = "Имя получателя")]
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Телефон получателя.</summary>
        [Required(ErrorMessage = "Введите телефон получателя")]
        [RegularExpression(@"^\+?[0-9\s\-()]{10,20}$", ErrorMessage = "Введите телефон, например +7 (900) 123-45-67")]
        [Display(Name = "Телефон получателя")]
        public string RecipientPhone { get; set; } = string.Empty;

        /// <summary>Способ оплаты.</summary>
        [Display(Name = "Способ оплаты")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Card;

        /// <summary>Анонимный заказ.</summary>
        [Display(Name = "Анонимная доставка (не называть отправителя)")]
        public bool IsAnonymous { get; set; }

        /// <summary>Комментарий к заказу.</summary>
        [StringLength(500, ErrorMessage = "Не более 500 символов")]
        [Display(Name = "Комментарий")]
        public string? Comment { get; set; }

        /// <summary>Корзина (заполняется на сервере, из формы не приходит и не проверяется).</summary>
        [BindNever]
        [ValidateNever]
        public CartViewModel Cart { get; set; } = new();

        /// <summary>Сохранённые адреса пользователя (заполняются на сервере, из формы не приходят и не проверяются).</summary>
        [BindNever]
        [ValidateNever]
        public IReadOnlyList<UserAddress> SavedAddresses { get; set; } = new List<UserAddress>();

        /// <summary>Свободные слоты (заполняются на сервере, из формы не приходят и не проверяются).</summary>
        [BindNever]
        [ValidateNever]
        public IReadOnlyList<SlotDay> SlotDays { get; set; } = new List<SlotDay>();

        /// <summary>Преобразует данные формы в запрос для фасада оформления.</summary>
        /// <returns>Запрос на оформление заказа.</returns>
        public CheckoutRequest ToRequest() => new()
        {
            DeliveryMethod = DeliveryMethod,
            Address = Address,
            SlotId = SlotId,
            RecipientName = RecipientName,
            RecipientPhone = RecipientPhone,
            PaymentMethod = PaymentMethod,
            IsAnonymous = IsAnonymous,
            Comment = Comment
        };
    }
}
