namespace Floris.Services
{
    /// <summary>Сервис хеширования и проверки паролей.</summary>
    public interface IPasswordService
    {
        /// <summary>Вычисляет хеш пароля (с солью). Пароль в открытом виде нигде не хранится.</summary>
        /// <param name="password">Пароль в открытом виде.</param>
        /// <returns>Строка хеша для хранения в БД.</returns>
        string Hash(string password);

        /// <summary>Проверяет пароль по сохранённому хешу.</summary>
        /// <param name="hash">Сохранённый хеш.</param>
        /// <param name="password">Введённый пароль.</param>
        /// <returns>Результат проверки.</returns>
        PasswordCheckResult Verify(string hash, string password);
    }
}
