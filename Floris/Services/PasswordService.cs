using Floris.Models;
using Microsoft.AspNetCore.Identity;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="IPasswordService"/> на стандартном алгоритме PBKDF2 из ASP.NET Core.</summary>
    public class PasswordService : IPasswordService
    {
        private readonly PasswordHasher<User> _hasher = new();

        // Хешер не использует данные пользователя, поэтому передаём пустой объект.
        private static readonly User Stub = new();

        /// <inheritdoc />
        public string Hash(string password)
        {
            return _hasher.HashPassword(Stub, password);
        }

        /// <inheritdoc />
        public PasswordCheckResult Verify(string hash, string password)
        {
            var result = _hasher.VerifyHashedPassword(Stub, hash, password);
            return result switch
            {
                PasswordVerificationResult.Success => PasswordCheckResult.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheckResult.SuccessRehashNeeded,
                _ => PasswordCheckResult.Failed
            };
        }
    }
}
