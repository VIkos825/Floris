using System.ComponentModel.DataAnnotations;

namespace Floris.ViewModels
{
    /// <summary>Данные формы адреса доставки.</summary>
    public class AddressFormViewModel
    {
        /// <summary>Идентификатор адреса (0 для нового).</summary>
        public int Id { get; set; }

        /// <summary>Название адреса («Дом», «Работа»).</summary>
        [Required(ErrorMessage = "Введите название")]
        [StringLength(50, ErrorMessage = "Не более 50 символов")]
        [Display(Name = "Название")]
        public string Title { get; set; } = string.Empty;

        /// <summary>Полный адрес.</summary>
        [Required(ErrorMessage = "Введите адрес")]
        [StringLength(300, ErrorMessage = "Не более 300 символов")]
        [Display(Name = "Адрес")]
        public string FullAddress { get; set; } = string.Empty;

        /// <summary>Использовать как адрес по умолчанию.</summary>
        [Display(Name = "Адрес по умолчанию")]
        public bool IsDefault { get; set; }
    }
}
