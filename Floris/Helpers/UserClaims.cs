using System.Globalization;
using System.Security.Claims;
using Floris.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Floris.Helpers
{
    /// <summary>Создание и чтение данных пользователя в cookie авторизации.</summary>
    public static class UserClaims
    {
        /// <summary>Имя claim'а с идентификатором магазина сотрудника.</summary>
        public const string StoreIdClaim = "store_id";

        /// <summary>Создаёт набор данных пользователя для cookie (идентификатор, email, имя, роль, магазин).</summary>
        /// <param name="user">Пользователь с загруженной ролью.</param>
        /// <returns>Объект, который сохраняется в cookie при входе.</returns>
        public static ClaimsPrincipal Create(User user)
        {
            var displayName = string.Join(" ",
                new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (string.IsNullOrEmpty(displayName))
            {
                displayName = user.Email;
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, displayName),
                new(ClaimTypes.Role, user.Role.Name)
            };
            if (user.StoreId.HasValue)
            {
                claims.Add(new Claim(StoreIdClaim, user.StoreId.Value.ToString(CultureInfo.InvariantCulture)));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }

        /// <summary>Возвращает идентификатор пользователя из cookie.</summary>
        /// <param name="principal">Текущий пользователь.</param>
        /// <returns>Идентификатор или null, если пользователь не вошёл.</returns>
        public static int? GetUserId(this ClaimsPrincipal principal)
        {
            var raw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : null;
        }

        /// <summary>Возвращает идентификатор магазина сотрудника из cookie.</summary>
        /// <param name="principal">Текущий пользователь.</param>
        /// <returns>Идентификатор магазина или null (клиент, администратор).</returns>
        public static int? GetStoreId(this ClaimsPrincipal principal)
        {
            var raw = principal.FindFirst(StoreIdClaim)?.Value;
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : null;
        }
    }
}
