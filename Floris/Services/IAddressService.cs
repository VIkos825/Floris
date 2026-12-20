using Floris.Models;
using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Сервис адресов доставки пользователя.</summary>
    public interface IAddressService
    {
        /// <summary>Максимум сохранённых адресов у одного пользователя.</summary>
        const int MaxAddresses = 10;

        /// <summary>Возвращает адреса пользователя: сначала адрес по умолчанию.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Список адресов.</returns>
        Task<IReadOnlyList<UserAddress>> GetUserAddressesAsync(int userId, CancellationToken ct = default);

        /// <summary>Возвращает адрес пользователя.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="addressId">Идентификатор адреса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Адрес или null, если его нет либо он чужой.</returns>
        Task<UserAddress?> GetAsync(int userId, int addressId, CancellationToken ct = default);

        /// <summary>Создаёт адрес (Id = 0) или обновляет существующий.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="model">Данные формы.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> SaveAsync(int userId, AddressFormViewModel model, CancellationToken ct = default);

        /// <summary>Удаляет адрес. Адрес, использованный в заказах, удалить нельзя.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="addressId">Идентификатор адреса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> DeleteAsync(int userId, int addressId, CancellationToken ct = default);

        /// <summary>Делает адрес адресом по умолчанию.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="addressId">Идентификатор адреса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат со сообщением для пользователя.</returns>
        Task<OperationResult> SetDefaultAsync(int userId, int addressId, CancellationToken ct = default);
    }
}
