using Floris.Models;
using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Кто работает с заказами: роль, магазин (для флориста и курьера) и идентификатор пользователя.</summary>
    /// <param name="Role">Имя роли (см. <see cref="RoleNames"/>).</param>
    /// <param name="StoreId">Магазин сотрудника; null у администратора (видит все магазины).</param>
    /// <param name="UserId">Идентификатор пользователя.</param>
    public sealed record StaffScope(string Role, int? StoreId, int UserId);

    /// <summary>Сервис заказов для сотрудников: список, просмотр, смена статуса, фото-отчёт.</summary>
    public interface IStaffOrderService
    {
        /// <summary>Возвращает заказы в пределах прав сотрудника.</summary>
        /// <param name="scope">Кто запрашивает.</param>
        /// <param name="filter">Фильтр списка (уже нормализованный).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Список заказов.</returns>
        Task<IReadOnlyList<StaffOrderListItem>> GetOrdersAsync(StaffScope scope, StaffOrderFilter filter, CancellationToken ct = default);

        /// <summary>Возвращает заказ для просмотра сотрудником.</summary>
        /// <param name="scope">Кто запрашивает.</param>
        /// <param name="orderId">Номер заказа.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Данные заказа или null, если заказа нет либо он вне прав сотрудника.</returns>
        Task<StaffOrderDetailsViewModel?> GetDetailsAsync(StaffScope scope, int orderId, CancellationToken ct = default);

        /// <summary>Меняет статус заказа с проверкой состояния и прав роли.</summary>
        /// <param name="scope">Кто меняет.</param>
        /// <param name="orderId">Номер заказа.</param>
        /// <param name="target">Новый статус.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> ChangeStatusAsync(StaffScope scope, int orderId, OrderStatus target, CancellationToken ct = default);

        /// <summary>Добавляет фото в фото-отчёт заказа.</summary>
        /// <param name="scope">Кто загружает.</param>
        /// <param name="orderId">Номер заказа.</param>
        /// <param name="file">Файл изображения.</param>
        /// <param name="type">Тип фото.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> AddPhotoAsync(StaffScope scope, int orderId, IFormFile file, PhotoType type, CancellationToken ct = default);
    }
}
