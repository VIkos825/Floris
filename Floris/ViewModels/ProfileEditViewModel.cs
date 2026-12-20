using System.ComponentModel.DataAnnotations;

namespace Floris.ViewModels
{
    /// <summary>Данные формы редактирования профиля.</summary>
    public class ProfileEditViewModel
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

        /// <summary>Телефон (необязательно).</summary>
        [RegularExpression(@"^\+?[0-9\s\-()]{10,20}$", ErrorMessage = "Введите телефон, например +7 (900) 123-45-67")]
        [Display(Name = "Телефон")]
        public string? Phone { get; set; }
    }

    /// <summary>Данные формы смены пароля.</summary>
    public class ChangePasswordViewModel
    {
        /// <summary>Текущий пароль.</summary>
        [Required(ErrorMessage = "Введите текущий пароль")]
        [DataType(DataType.Password)]
        [Display(Name = "Текущий пароль")]
        public string CurrentPassword { get; set; } = string.Empty;

        /// <summary>Новый пароль: от 8 символов, минимум одна буква и одна цифра.</summary>
        [Required(ErrorMessage = "Введите новый пароль")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Пароль должен содержать от 8 до 100 символов")]
        [RegularExpression(@"^(?=.*[A-Za-zА-Яа-яЁё])(?=.*[0-9]).*$", ErrorMessage = "Пароль должен содержать хотя бы одну букву и одну цифру")]
        [DataType(DataType.Password)]
        [Display(Name = "Новый пароль")]
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>Повтор нового пароля.</summary>
        [Required(ErrorMessage = "Повторите новый пароль")]
        [Compare(nameof(NewPassword), ErrorMessage = "Пароли не совпадают")]
        [DataType(DataType.Password)]
        [Display(Name = "Повтор нового пароля")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
