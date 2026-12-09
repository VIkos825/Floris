using System.ComponentModel.DataAnnotations;

namespace Floris.ViewModels
{
    /// <summary>Данные формы входа.</summary>
    public class LoginViewModel
    {
        /// <summary>Электронная почта.</summary>
        [Required(ErrorMessage = "Введите email")]
        [EmailAddress(ErrorMessage = "Некорректный email")]
        [StringLength(256, ErrorMessage = "Не более 256 символов")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>Пароль.</summary>
        [Required(ErrorMessage = "Введите пароль")]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = string.Empty;

        /// <summary>Запомнить вход на этом устройстве.</summary>
        [Display(Name = "Запомнить меня")]
        public bool RememberMe { get; set; }

        /// <summary>Адрес, на который вернуть пользователя после входа.</summary>
        public string? ReturnUrl { get; set; }
    }
}
