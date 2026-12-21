namespace Floris.Services
{
    /// <summary>Результат сохранения изображения.</summary>
    /// <param name="Succeeded">Сохранено ли изображение.</param>
    /// <param name="Url">Адрес сохранённого файла на сайте.</param>
    /// <param name="Error">Причина отказа для пользователя.</param>
    public sealed record ImageSaveResult(bool Succeeded, string? Url, string? Error);

    /// <summary>Хранилище загруженных изображений (фото заказов, фото товаров).</summary>
    public interface IImageStorage
    {
        /// <summary>Проверяет и сохраняет изображение.</summary>
        /// <param name="file">Загруженный файл.</param>
        /// <param name="subfolder">Подпапка внутри uploads (задаётся кодом, не пользователем).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат с адресом файла или текстом ошибки.</returns>
        Task<ImageSaveResult> SaveAsync(IFormFile file, string subfolder, CancellationToken ct = default);
    }
}
