using Floris.Data;
using Floris.Models;
using Floris.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="IAccountService"/> на Entity Framework Core.</summary>
    public class AccountService : IAccountService
    {
        private const string InvalidCredentials = "Неверный email или пароль.";

        private readonly FlorisDbContext _db;
        private readonly IPasswordService _passwords;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        /// <param name="passwords">Сервис хеширования паролей.</param>
        public AccountService(FlorisDbContext db, IPasswordService passwords)
        {
            _db = db;
            _passwords = passwords;
        }

        /// <inheritdoc />
        public async Task<AuthResult> RegisterAsync(RegisterViewModel model, CancellationToken ct = default)
        {
            var email = NormalizeEmail(model.Email);

            if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            {
                return AuthResult.Failure("Пользователь с таким email уже зарегистрирован.");
            }

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == RoleNames.Client, ct);
            if (role == null)
            {
                return AuthResult.Failure("Не удалось завершить регистрацию. Обратитесь к администратору.");
            }

            var user = new User
            {
                Email = email,
                PasswordHash = _passwords.Hash(model.Password),
                FirstName = model.FirstName.Trim(),
                LastName = string.IsNullOrWhiteSpace(model.LastName) ? null : model.LastName.Trim(),
                Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                RoleId = role.Id
            };

            _db.Users.Add(user);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Например, два одинаковых email зарегистрировались одновременно (сработал уникальный индекс).
                return AuthResult.Failure("Не удалось сохранить пользователя. Возможно, такой email уже зарегистрирован.");
            }

            user.Role = role;
            return AuthResult.Success(user);
        }

        /// <inheritdoc />
        public async Task<AuthResult> LoginAsync(string email, string password, CancellationToken ct = default)
        {
            var normalized = NormalizeEmail(email);
            var user = await _db.Users.Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == normalized, ct);

            if (user == null)
            {
                // Тратим то же время, что и при проверке реального пароля,
                // чтобы по скорости ответа нельзя было узнать, есть ли такой email.
                _passwords.Hash(password);
                return AuthResult.Failure(InvalidCredentials);
            }

            var check = _passwords.Verify(user.PasswordHash, password);
            if (check == PasswordCheckResult.Failed)
            {
                return AuthResult.Failure(InvalidCredentials);
            }

            if (check == PasswordCheckResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwords.Hash(password);
                await _db.SaveChangesAsync(ct);
            }

            return AuthResult.Success(user);
        }

        /// <inheritdoc />
        public async Task<User?> GetByIdAsync(int userId, CancellationToken ct = default)
        {
            return await _db.Users.AsNoTracking()
                .Include(u => u.Role)
                .Include(u => u.Store)
                .FirstOrDefaultAsync(u => u.Id == userId, ct);
        }

        /// <inheritdoc />
        public async Task<OperationResult> UpdateProfileAsync(int userId, ProfileEditViewModel model, CancellationToken ct = default)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user == null)
            {
                return OperationResult.Fail("Пользователь не найден.");
            }

            user.FirstName = model.FirstName.Trim();
            user.LastName = string.IsNullOrWhiteSpace(model.LastName) ? null : model.LastName.Trim();
            user.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
            await _db.SaveChangesAsync(ct);

            return OperationResult.Ok("Профиль обновлён.");
        }

        /// <inheritdoc />
        public async Task<OperationResult> ChangePasswordAsync(int userId, string currentPassword, string newPassword,
                                                               CancellationToken ct = default)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user == null)
            {
                return OperationResult.Fail("Пользователь не найден.");
            }

            if (_passwords.Verify(user.PasswordHash, currentPassword) == PasswordCheckResult.Failed)
            {
                return OperationResult.Fail("Текущий пароль указан неверно.");
            }

            user.PasswordHash = _passwords.Hash(newPassword);
            await _db.SaveChangesAsync(ct);

            return OperationResult.Ok("Пароль изменён.");
        }

        /// <summary>Приводит email к единому виду: без пробелов по краям, в нижнем регистре.</summary>
        /// <param name="email">Введённый email.</param>
        /// <returns>Нормализованный email.</returns>
        private static string NormalizeEmail(string email)
        {
            return email.Trim().ToLowerInvariant();
        }
    }
}
