namespace Floris.Services
{
    /// <summary>Результат проверки пароля.</summary>
    public enum PasswordCheckResult
    {
        /// <summary>Пароль неверный.</summary>
        Failed,
        /// <summary>Пароль верный.</summary>
        Success,
        /// <summary>Пароль верный, но хеш устарел и его нужно пересчитать.</summary>
        SuccessRehashNeeded
    }
}
