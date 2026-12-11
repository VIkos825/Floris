using System.Globalization;

namespace Floris.Services
{
    /// <summary>
    /// Хранит корзину в cookie в виде «id:количество,id:количество». Корзина переживает перезапуск сервера.
    /// Подделка cookie безопасна: в ней нет цен, а все данные проверяются при чтении и оформлении.
    /// </summary>
    public class CookieCartStorage : ICartStorage
    {
        /// <summary>Имя cookie корзины.</summary>
        public const string CookieName = "floris_cart";

        private const string CacheKey = "Floris.Cart";

        private readonly IHttpContextAccessor _accessor;

        /// <summary>Создаёт хранилище.</summary>
        /// <param name="accessor">Доступ к текущему HTTP-запросу.</param>
        public CookieCartStorage(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        /// <inheritdoc />
        public IReadOnlyList<CartEntry> Load()
        {
            var context = _accessor.HttpContext;
            if (context == null) return new List<CartEntry>();

            if (context.Items.TryGetValue(CacheKey, out var cached) && cached is List<CartEntry> list)
            {
                return list;
            }

            context.Request.Cookies.TryGetValue(CookieName, out var raw);
            var parsed = Parse(raw);
            context.Items[CacheKey] = parsed;
            return parsed;
        }

        /// <inheritdoc />
        public void Save(IEnumerable<CartEntry> entries)
        {
            var context = _accessor.HttpContext;
            if (context == null) return;

            var list = Normalize(entries);
            context.Items[CacheKey] = list;

            if (list.Count == 0)
            {
                context.Response.Cookies.Delete(CookieName);
                return;
            }

            var value = string.Join(",", list.Select(e =>
                $"{e.ProductId.ToString(CultureInfo.InvariantCulture)}:{e.Quantity.ToString(CultureInfo.InvariantCulture)}"));

            context.Response.Cookies.Append(CookieName, value, new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(30),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
        }

        /// <inheritdoc />
        public void Clear()
        {
            Save(Array.Empty<CartEntry>());
        }

        /// <summary>Разбирает строку cookie, отбрасывая некорректные части.</summary>
        /// <param name="raw">Значение cookie.</param>
        /// <returns>Список позиций.</returns>
        private static List<CartEntry> Parse(string? raw)
        {
            var result = new List<CartEntry>();
            if (string.IsNullOrWhiteSpace(raw)) return result;

            foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var pair = part.Split(':');
                if (pair.Length == 2
                    && int.TryParse(pair[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
                    && int.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty))
                {
                    result.Add(new CartEntry(id, qty));
                }
            }
            return Normalize(result);
        }

        /// <summary>Объединяет повторы, ограничивает количество и число позиций.</summary>
        /// <param name="entries">Исходные позиции.</param>
        /// <returns>Корректный список позиций.</returns>
        private static List<CartEntry> Normalize(IEnumerable<CartEntry> entries)
        {
            return entries
                .Where(e => e.ProductId > 0 && e.Quantity > 0)
                .GroupBy(e => e.ProductId)
                .Select(g => new CartEntry(g.Key, Math.Min(g.Sum(e => e.Quantity), CartLimits.MaxQuantityPerLine)))
                .Take(CartLimits.MaxLines)
                .ToList();
        }
    }
}
