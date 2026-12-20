using Floris.Models;
using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Сервис учётных записей: регистрация, проверка входа, чтение пользователя.</summary>
    public interface IAccountService
    {
        /// <summary>Регистрирует нового клиента.</summary>
        /// <param name="model">Данные формы регистрации (уже прошли проверку атрибутов).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат с созданным пользователем или текстом ошибки.</returns>
        Task<AuthResult> RegisterAsync(RegisterViewModel model, CancellationToken ct = default);

        /// <summary>Проверяет email и пароль.</summary>
        /// <param name="email">Электронная почта.</param>
        /// <param name="password">Пароль в открытом виде.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат с пользователем или общей ошибкой «неверный email или пароль».</returns>
        Task<AuthResult> LoginAsync(string email, string password, CancellationToken ct = default);

        /// <summary>Обновляет имя, фамилию и телефон пользователя.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="model">Данные формы редактирования профиля.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> UpdateProfileAsync(int userId, ProfileEditViewModel model, CancellationToken ct = default);

        /// <summary>Меняет пароль пользователя после проверки текущего.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="currentPassword">Текущий пароль.</param>
        /// <param name="newPassword">Новый пароль.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> ChangePasswordAsync(int userId, string currentPassword, string newPassword, CancellationToken ct = default);

        /// <summary>Возвращает пользователя с ролью и магазином.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Пользователь или null.</returns>
        Task<User?> GetByIdAsync(int userId, CancellationToken ct = default);
    }
}
