namespace Floris.Services
{
    /// <summary>Результат простой операции: успех или ошибка с сообщением для пользователя.</summary>
    public class OperationResult
    {
        /// <summary>Успешно ли выполнена операция.</summary>
        public bool Succeeded { get; private init; }

        /// <summary>Сообщение для пользователя.</summary>
        public string? Message { get; private init; }

        /// <summary>Создаёт успешный результат.</summary>
        /// <param name="message">Необязательное сообщение об успехе.</param>
        /// <returns>Результат.</returns>
        public static OperationResult Ok(string? message = null) => new() { Succeeded = true, Message = message };

        /// <summary>Создаёт результат с ошибкой.</summary>
        /// <param name="message">Текст ошибки.</param>
        /// <returns>Результат.</returns>
        public static OperationResult Fail(string message) => new() { Succeeded = false, Message = message };
    }
}
