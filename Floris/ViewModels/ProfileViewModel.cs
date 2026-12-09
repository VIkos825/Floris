using Floris.Helpers;
using Floris.Models;

namespace Floris.ViewModels
{
    /// <summary>Данные страницы профиля.</summary>
    public class ProfileViewModel
    {
        /// <summary>Электронная почта.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Имя и фамилия.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Телефон.</summary>
        public string? Phone { get; set; }

        /// <summary>Название роли для показа.</summary>
        public string RoleDisplayName { get; set; } = string.Empty;

        /// <summary>Магазин сотрудника (для клиентов пусто).</summary>
        public string? StoreName { get; set; }

        /// <summary>Дата регистрации (UTC).</summary>
        public DateTime RegisteredAt { get; set; }

        /// <summary>Создаёт модель профиля из пользователя.</summary>
        /// <param name="user">Пользователь с загруженными ролью и магазином.</param>
        /// <returns>Модель для страницы.</returns>
        public static ProfileViewModel FromUser(User user)
        {
            var fullName = string.Join(" ",
                new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));

            return new ProfileViewModel
            {
                Email = user.Email,
                FullName = string.IsNullOrEmpty(fullName) ? "—" : fullName,
                Phone = user.Phone,
                RoleDisplayName = user.Role.Name.ToDisplayName(),
                StoreName = user.Store?.Name,
                RegisteredAt = user.CreatedAt
            };
        }
    }
}
