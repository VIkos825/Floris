namespace Floris.Services
{
    /// <summary>
    /// Реализация <see cref="IImageStorage"/>: файлы лежат в wwwroot/uploads. Проверяются размер, расширение
    /// и «сигнатура» файла (первые байты), чтобы под видом картинки нельзя было загрузить что-то другое.
    /// Имя файла генерируется заново, поэтому имя, пришедшее от пользователя, на путь не влияет.
    /// </summary>
    public class ImageStorage : IImageStorage
    {
        /// <summary>Максимальный размер файла (5 МБ).</summary>
        public const long MaxBytes = 5 * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions = new() { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly IWebHostEnvironment _env;

        /// <summary>Создаёт хранилище.</summary>
        /// <param name="env">Сведения о папке wwwroot.</param>
        public ImageStorage(IWebHostEnvironment env)
        {
            _env = env;
        }

        /// <inheritdoc />
        public async Task<ImageSaveResult> SaveAsync(IFormFile file, string subfolder, CancellationToken ct = default)
        {
            if (file == null || file.Length == 0)
            {
                return new ImageSaveResult(false, null, "Выберите файл с фотографией.");
            }
            if (file.Length > MaxBytes)
            {
                return new ImageSaveResult(false, null, "Файл больше 5 МБ.");
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return new ImageSaveResult(false, null, "Допустимы только файлы JPG, PNG и WEBP.");
            }

            var header = new byte[12];
            await using (var probe = file.OpenReadStream())
            {
                var read = await probe.ReadAsync(header.AsMemory(0, header.Length), ct);
                if (read < header.Length || !HasValidSignature(header, extension))
                {
                    return new ImageSaveResult(false, null, "Файл не похож на изображение.");
                }
            }

            var folder = Path.Combine(_env.WebRootPath, "uploads", subfolder);
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + extension;
            await using (var target = File.Create(Path.Combine(folder, fileName)))
            {
                await file.CopyToAsync(target, ct);
            }

            return new ImageSaveResult(true, $"/uploads/{subfolder}/{fileName}", null);
        }

        /// <summary>Сверяет первые байты файла с форматом, заявленным расширением.</summary>
        /// <param name="header">Первые 12 байт файла.</param>
        /// <param name="extension">Расширение файла в нижнем регистре.</param>
        /// <returns>true, если байты соответствуют формату.</returns>
        private static bool HasValidSignature(byte[] header, string extension)
        {
            return extension switch
            {
                ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
                ".webp" => header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                           && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
                _ => false
            };
        }
    }
}
