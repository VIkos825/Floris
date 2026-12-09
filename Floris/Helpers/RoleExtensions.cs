using Floris.Models;

namespace Floris.Helpers
{
    /// <summary>Расширения для отображения ролей.</summary>
    public static class RoleExtensions
    {
        /// <summary>Возвращает русское название роли.</summary>
        /// <param name="roleName">Имя роли (см. <see cref="RoleNames"/>).</param>
        /// <returns>Название для показа пользователю.</returns>
        public static string ToDisplayName(this string roleName)
        {
            return roleName switch
            {
                RoleNames.Client => "Клиент",
                RoleNames.Florist => "Флорист",
                RoleNames.Courier => "Курьер",
                RoleNames.Admin => "Администратор",
                _ => roleName
            };
        }
    }
}
