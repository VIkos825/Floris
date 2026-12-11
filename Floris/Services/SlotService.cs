using Floris.Data;
using Floris.Helpers;
using Floris.Models;
using Floris.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Floris.Services
{
    /// <summary>Реализация <see cref="ISlotService"/>: окна 10–20 по два часа, слоты создаются по мере необходимости.</summary>
    public class SlotService : ISlotService
    {
        /// <summary>На сколько дней вперёд доступна запись.</summary>
        private const int DaysAhead = 7;

        /// <summary>За сколько минут до начала слота запись закрывается.</summary>
        private const int LeadMinutes = 60;

        private static readonly (TimeSpan From, TimeSpan To, decimal Surcharge)[] Windows =
        {
            (TimeSpan.FromHours(10), TimeSpan.FromHours(12), 0m),
            (TimeSpan.FromHours(12), TimeSpan.FromHours(14), 0m),
            (TimeSpan.FromHours(14), TimeSpan.FromHours(16), 0m),
            (TimeSpan.FromHours(16), TimeSpan.FromHours(18), 0m),
            (TimeSpan.FromHours(18), TimeSpan.FromHours(20), 100m)
        };

        private readonly FlorisDbContext _db;

        /// <summary>Создаёт сервис.</summary>
        /// <param name="db">Контекст базы данных.</param>
        public SlotService(FlorisDbContext db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SlotDay>> GetAvailableSlotsAsync(Store store, CancellationToken ct = default)
        {
            var now = StoreTime.LocalNow(store.City.Timezone);
            var today = now.Date;
            await EnsureSlotsAsync(store.Id, today, ct);

            var last = today.AddDays(DaysAhead - 1);
            var slots = await _db.DeliverySlots.AsNoTracking()
                .Where(s => s.StoreId == store.Id && s.SlotDate >= today && s.SlotDate <= last)
                .OrderBy(s => s.SlotDate).ThenBy(s => s.TimeFrom)
                .ToListAsync(ct);

            return slots
                .Where(s => s.HasFreePlaces && IsOpenForBooking(s, now))
                .GroupBy(s => s.SlotDate.Date)
                .Select(g => new SlotDay { Date = g.Key, Slots = g.ToList() })
                .ToList();
        }

        /// <inheritdoc />
        public async Task<DeliverySlot?> GetBookableSlotAsync(Store store, int slotId, CancellationToken ct = default)
        {
            var slot = await _db.DeliverySlots.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == slotId && s.StoreId == store.Id, ct);
            if (slot == null) return null;

            var now = StoreTime.LocalNow(store.City.Timezone);
            return slot.HasFreePlaces && IsOpenForBooking(slot, now) ? slot : null;
        }

        /// <inheritdoc />
        public async Task<bool> TryBookAsync(int slotId, CancellationToken ct = default)
        {
            // Одно условное обновление: два покупателя одновременно не займут последнее место.
            var rows = await _db.DeliverySlots
                .Where(s => s.Id == slotId && s.BookedOrders < s.MaxOrders)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.BookedOrders, s => s.BookedOrders + 1), ct);
            return rows > 0;
        }

        /// <inheritdoc />
        public async Task ReleaseAsync(int slotId, CancellationToken ct = default)
        {
            await _db.DeliverySlots
                .Where(s => s.Id == slotId && s.BookedOrders > 0)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.BookedOrders, s => s.BookedOrders - 1), ct);
        }

        /// <summary>Проверяет, что до начала слота осталось больше положенного времени.</summary>
        /// <param name="slot">Слот.</param>
        /// <param name="now">Текущее местное время магазина.</param>
        /// <returns>true, если слот ещё открыт для записи.</returns>
        private static bool IsOpenForBooking(DeliverySlot slot, DateTime now)
        {
            return slot.SlotDate.Date.Add(slot.TimeFrom) >= now.AddMinutes(LeadMinutes);
        }

        /// <summary>Создаёт недостающие слоты магазина на ближайшие дни.</summary>
        /// <param name="storeId">Идентификатор магазина.</param>
        /// <param name="start">Первая дата (сегодня по времени магазина).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        private async Task EnsureSlotsAsync(int storeId, DateTime start, CancellationToken ct)
        {
            var end = start.AddDays(DaysAhead);
            var existing = await _db.DeliverySlots.AsNoTracking()
                .Where(s => s.StoreId == storeId && s.SlotDate >= start && s.SlotDate < end)
                .Select(s => new { s.SlotDate, s.TimeFrom })
                .ToListAsync(ct);
            var known = existing.Select(e => (e.SlotDate.Date, e.TimeFrom)).ToHashSet();

            var toAdd = new List<DeliverySlot>();
            for (var day = 0; day < DaysAhead; day++)
            {
                var date = start.AddDays(day);
                foreach (var window in Windows)
                {
                    if (known.Contains((date, window.From))) continue;
                    toAdd.Add(new DeliverySlot
                    {
                        StoreId = storeId,
                        SlotDate = date,
                        TimeFrom = window.From,
                        TimeTo = window.To,
                        MaxOrders = 5,
                        Surcharge = window.Surcharge
                    });
                }
            }

            if (toAdd.Count == 0) return;

            _db.DeliverySlots.AddRange(toAdd);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Параллельный запрос уже создал те же слоты (сработал уникальный индекс): наши копии отбрасываем.
                foreach (var entry in _db.ChangeTracker.Entries<DeliverySlot>()
                             .Where(e => e.State == EntityState.Added).ToList())
                {
                    entry.State = EntityState.Detached;
                }
            }
        }
    }
}
