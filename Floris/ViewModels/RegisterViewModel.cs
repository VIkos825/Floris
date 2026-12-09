using System.ComponentModel.DataAnnotations;

namespace Floris.ViewModels
{
    /// <summary>Данные формы регистрации клиента.</summary>
    public class RegisterViewModel
    {
        /// <summary>Имя.</summary>
        [Required(ErrorMessage = "Введите имя")]
        [StringLength(100, ErrorMessage = "Не более 100 символов")]
        [Display(Name = "Имя")]
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Фамилия (необязательно).</summary>
        [StringLength(100, ErrorMessage = "Не более 100 символов")]
        [Display(Name = "Фамилия")]
        public string? LastName { get; set; }

        /// <summary>Электронная почта (используется как логин).</summary>
        [Required(ErrorMessage = "Введите email")]
        [EmailAddress(ErrorMessage = "Некорректный email")]
        [StringLength(256, ErrorMessage = "Не более 256 символов")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>Телефон (необязательно).</summary>
        [RegularExpression(@"^\+?[0-9\s\-()]{10,20}$", ErrorMessage = "Введите телефон, например +7 (900) 123-45-67")]
        [Display(Name = "Телефон")]
        public string? Phone { get; set; }

        /// <summary>Пароль: от 8 символов, минимум одна буква и одна цифра.</summary>
        [Required(ErrorMessage = "Введите пароль")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Пароль должен содержать от 8 до 100 символов")]
        [RegularExpression(@"^(?=.*[A-Za-zА-Яа-яЁё])(?=.*[0-9]).*$", ErrorMessage = "Пароль должен содержать хотя бы одну букву и одну цифру")]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = string.Empty;

        /// <summary>Повтор пароля.</summary>
        [Required(ErrorMessage = "Повторите пароль")]
        [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают")]
        [DataType(DataType.Password)]
        [Display(Name = "Повтор пароля")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
