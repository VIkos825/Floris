using Floris.Models;

namespace Floris.Services
{
    /// <summary>Результат регистрации или входа.</summary>
    public class AuthResult
    {
        /// <summary>Успешно ли выполнена операция.</summary>
        public bool Succeeded { get; private init; }

        /// <summary>Сообщение об ошибке для пользователя.</summary>
        public string? Error { get; private init; }

        /// <summary>Пользователь (с загруженной ролью) при успехе.</summary>
        public User? User { get; private init; }

        /// <summary>Создаёт успешный результат.</summary>
        /// <param name="user">Пользователь.</param>
        /// <returns>Результат с пользователем.</returns>
        public static AuthResult Success(User user) => new() { Succeeded = true, User = user };

        /// <summary>Создаёт результат с ошибкой.</summary>
        /// <param name="error">Текст ошибки для пользователя.</param>
        /// <returns>Результат с ошибкой.</returns>
        public static AuthResult Failure(string error) => new() { Succeeded = false, Error = error };
    }
}
