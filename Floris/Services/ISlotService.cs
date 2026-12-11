using Floris.Models;
using Floris.ViewModels;

namespace Floris.Services
{
    /// <summary>Сервис слотов доставки и самовывоза.</summary>
    public interface ISlotService
    {
        /// <summary>Возвращает свободные слоты магазина на ближайшую неделю (недостающие слоты создаются автоматически).</summary>
        /// <param name="store">Магазин с загруженным городом.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Слоты, сгруппированные по дням.</returns>
        Task<IReadOnlyList<SlotDay>> GetAvailableSlotsAsync(Store store, CancellationToken ct = default);

        /// <summary>Возвращает слот, если он принадлежит магазину, ещё не прошёл и в нём есть места.</summary>
        /// <param name="store">Магазин с загруженным городом.</param>
        /// <param name="slotId">Идентификатор слота.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Слот или null.</returns>
        Task<DeliverySlot?> GetBookableSlotAsync(Store store, int slotId, CancellationToken ct = default);

        /// <summary>Занимает одно место в слоте (атомарно, без превышения лимита).</summary>
        /// <param name="slotId">Идентификатор слота.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>true, если место занято; false, если мест не осталось.</returns>
        Task<bool> TryBookAsync(int slotId, CancellationToken ct = default);

        /// <summary>Освобождает одно место в слоте (при отмене заказа).</summary>
        /// <param name="slotId">Идентификатор слота.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        Task ReleaseAsync(int slotId, CancellationToken ct = default);
    }
}
