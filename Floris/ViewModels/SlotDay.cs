using Floris.Models;

namespace Floris.ViewModels
{
    /// <summary>Свободные слоты доставки на один день.</summary>
    public class SlotDay
    {
        /// <summary>Дата.</summary>
        public DateTime Date { get; set; }

        /// <summary>Слоты дня, в которых есть свободные места.</summary>
        public IReadOnlyList<DeliverySlot> Slots { get; set; } = new List<DeliverySlot>();
    }
}
