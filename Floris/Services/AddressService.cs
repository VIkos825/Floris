using Floris.Data;
using Floris.Models;
using Floris.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="IAddressService"/> на Entity Framework Core.</summary>
    public class AddressService : IAddressService
    {
        private readonly FlorisDbContext _db;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        public AddressService(FlorisDbContext db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<UserAddress>> GetUserAddressesAsync(int userId, CancellationToken ct = default)
        {
            return await _db.UserAddresses.AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Id)
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<UserAddress?> GetAsync(int userId, int addressId, CancellationToken ct = default)
        {
            return await _db.UserAddresses.AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct);
        }

        /// <inheritdoc />
        public async Task<OperationResult> SaveAsync(int userId, AddressFormViewModel model, CancellationToken ct = default)
        {
            var title = model.Title.Trim();
            var fullAddress = model.FullAddress.Trim();

            if (await _db.UserAddresses.AnyAsync(a => a.UserId == userId && a.Id != model.Id && a.FullAddress == fullAddress, ct))
            {
                return OperationResult.Fail("Такой адрес уже сохранён.");
            }

            UserAddress address;
            if (model.Id == 0)
            {
                var count = await _db.UserAddresses.CountAsync(a => a.UserId == userId, ct);
                if (count >= IAddressService.MaxAddresses)
                {
                    return OperationResult.Fail($"Можно сохранить не более {IAddressService.MaxAddresses} адресов.");
                }

                address = new UserAddress { UserId = userId };
                _db.UserAddresses.Add(address);
            }
            else
            {
                var existing = await _db.UserAddresses.FirstOrDefaultAsync(a => a.Id == model.Id && a.UserId == userId, ct);
                if (existing == null)
                {
                    return OperationResult.Fail("Адрес не найден.");
                }
                address = existing;
            }

            address.Title = title;
            address.FullAddress = fullAddress;
            await _db.SaveChangesAsync(ct);

            // Адрес по умолчанию: тот, что отмечен, а если у пользователя вообще нет такого — этот.
            var hasDefault = await _db.UserAddresses.AnyAsync(a => a.UserId == userId && a.IsDefault && a.Id != address.Id, ct);
            if (model.IsDefault || !hasDefault)
            {
                await SetDefaultInternalAsync(userId, address.Id, ct);
            }
            else if (address.IsDefault && !model.IsDefault)
            {
                // Снять отметку можно, только если есть другой адрес по умолчанию (он есть: hasDefault == true).
                await _db.UserAddresses.Where(a => a.Id == address.Id)
                    .ExecuteUpdateAsync(set => set.SetProperty(a => a.IsDefault, false), ct);
            }

            return OperationResult.Ok("Адрес сохранён.");
        }

        /// <inheritdoc />
        public async Task<OperationResult> DeleteAsync(int userId, int addressId, CancellationToken ct = default)
        {
            var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct);
            if (address == null)
            {
                return OperationResult.Fail("Адрес не найден.");
            }

            if (await _db.Orders.AnyAsync(o => o.DeliveryAddressId == addressId, ct))
            {
                return OperationResult.Fail("Этот адрес использован в заказах, поэтому его нельзя удалить.");
            }

            var wasDefault = address.IsDefault;
            _db.UserAddresses.Remove(address);
            await _db.SaveChangesAsync(ct);

            if (wasDefault)
            {
                var next = await _db.UserAddresses.Where(a => a.UserId == userId).OrderBy(a => a.Id).FirstOrDefaultAsync(ct);
                if (next != null)
                {
                    await SetDefaultInternalAsync(userId, next.Id, ct);
                }
            }
            return OperationResult.Ok("Адрес удалён.");
        }

        /// <inheritdoc />
        public async Task<OperationResult> SetDefaultAsync(int userId, int addressId, CancellationToken ct = default)
        {
            if (!await _db.UserAddresses.AnyAsync(a => a.Id == addressId && a.UserId == userId, ct))
            {
                return OperationResult.Fail("Адрес не найден.");
            }

            await SetDefaultInternalAsync(userId, addressId, ct);
            return OperationResult.Ok("Адрес по умолчанию изменён.");
        }

        /// <summary>Делает один адрес адресом по умолчанию, а у остальных снимает отметку.</summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="addressId">Идентификатор адреса.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        private async Task SetDefaultInternalAsync(int userId, int addressId, CancellationToken ct)
        {
            await _db.UserAddresses.Where(a => a.UserId == userId && a.Id != addressId && a.IsDefault)
                .ExecuteUpdateAsync(set => set.SetProperty(a => a.IsDefault, false), ct);
            await _db.UserAddresses.Where(a => a.Id == addressId)
                .ExecuteUpdateAsync(set => set.SetProperty(a => a.IsDefault, true), ct);
        }
    }
}
