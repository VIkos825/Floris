using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Сервис управления каталогом и складом для администратора.</summary>
    public interface IAdminCatalogService
    {
        /// <summary>Возвращает все товары (включая скрытые).</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Список товаров.</returns>
        Task<IReadOnlyList<AdminProductListItem>> GetProductsAsync(CancellationToken ct = default);

        /// <summary>Возвращает данные формы товара.</summary>
        /// <param name="productId">Идентификатор товара; 0 или меньше — пустая форма для нового товара.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Модель формы или null, если товар не найден.</returns>
        Task<ProductFormViewModel?> GetProductFormAsync(int productId, CancellationToken ct = default);

        /// <summary>Подставляет в форму список категорий.</summary>
        /// <param name="model">Модель формы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        Task FillCategoriesAsync(ProductFormViewModel model, CancellationToken ct = default);

        /// <summary>Создаёт или обновляет товар, при необходимости сохраняя новое фото.</summary>
        /// <param name="model">Данные формы.</param>
        /// <param name="photo">Загруженное фото (необязательно).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> SaveProductAsync(ProductFormViewModel model, IFormFile? photo, CancellationToken ct = default);

        /// <summary>Включает или скрывает товар в каталоге.</summary>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="isAvailable">Новое значение.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> SetAvailabilityAsync(int productId, bool isAvailable, CancellationToken ct = default);

        /// <summary>Возвращает остатки всех товаров в магазине.</summary>
        /// <param name="storeId">Идентификатор магазина.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Строки остатков.</returns>
        Task<IReadOnlyList<StockRowViewModel>> GetStockAsync(int storeId, CancellationToken ct = default);

        /// <summary>Оформляет поступление: добавляет в магазин новую партию товара по базовой цене.</summary>
        /// <param name="storeId">Идентификатор магазина.</param>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="quantity">Сколько штук поступило.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> AddStockAsync(int storeId, int productId, int quantity, CancellationToken ct = default);
    }
}
