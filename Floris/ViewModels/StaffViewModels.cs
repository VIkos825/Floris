using Floris.Helpers;
using Floris.Models;

namespace Floris.ViewModels
{
    /// <summary>Фильтр списка заказов в панели сотрудника.</summary>
    public class StaffOrderFilter
    {
        /// <summary>Вкладка: «active» — заказы в работе, «done» — выполненные и отменённые.</summary>
        public string? Tab { get; set; }

        /// <summary>Магазин (используется только администратором).</summary>
        public int? StoreId { get; set; }

        /// <summary>Приводит значение вкладки к допустимому.</summary>
        public void Normalize()
        {
            Tab = Tab == "done" ? "done" : "active";
        }
    }

    /// <summary>Строка списка заказов в панели сотрудника.</summary>
    public class StaffOrderListItem
    {
        /// <summary>Номер заказа.</summary>
        public int Id { get; set; }

        /// <summary>Статус.</summary>
        public OrderStatus Status { get; set; }

        /// <summary>Название магазина.</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Дата слота.</summary>
        public DateTime SlotDate { get; set; }

        /// <summary>Начало слота.</summary>
        public TimeSpan TimeFrom { get; set; }

        /// <summary>Конец слота.</summary>
        public TimeSpan TimeTo { get; set; }

        /// <summary>Способ получения.</summary>
        public DeliveryMethod DeliveryMethod { get; set; }

        /// <summary>Имя получателя.</summary>
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Телефон получателя.</summary>
        public string RecipientPhone { get; set; } = string.Empty;

        /// <summary>Адрес доставки (null при самовывозе).</summary>
        public string? Address { get; set; }

        /// <summary>Сумма заказа.</summary>
        public decimal TotalAmount { get; set; }

        /// <summary>Сколько штук в заказе.</summary>
        public int ItemsCount { get; set; }

        /// <summary>Дата и время слота для показа.</summary>
        public string SlotText => $"{SlotDate:dd.MM} {TimeFrom.ToTimeText()}–{TimeTo.ToTimeText()}";
    }

    /// <summary>Данные страницы списка заказов в панели сотрудника.</summary>
    public class StaffOrdersViewModel
    {
        /// <summary>Заголовок страницы (зависит от роли).</summary>
        public string Heading { get; set; } = string.Empty;

        /// <summary>Текущий фильтр.</summary>
        public StaffOrderFilter Filter { get; set; } = new();

        /// <summary>Заказы.</summary>
        public IReadOnlyList<StaffOrderListItem> Items { get; set; } = new List<StaffOrderListItem>();

        /// <summary>Магазины для фильтра (только у администратора).</summary>
        public IReadOnlyList<Store> Stores { get; set; } = new List<Store>();

        /// <summary>Вошёл ли администратор.</summary>
        public bool IsAdmin { get; set; }
    }

    /// <summary>Данные страницы заказа в панели сотрудника.</summary>
    public class StaffOrderDetailsViewModel
    {
        /// <summary>Данные заказа.</summary>
        public OrderDetailsViewModel Order { get; set; } = null!;

        /// <summary>Имя клиента.</summary>
        public string CustomerName { get; set; } = string.Empty;

        /// <summary>Email клиента.</summary>
        public string CustomerEmail { get; set; } = string.Empty;

        /// <summary>Телефон клиента.</summary>
        public string? CustomerPhone { get; set; }

        /// <summary>Статусы, которые эта роль может установить сейчас.</summary>
        public IReadOnlyList<OrderStatus> AvailableStatuses { get; set; } = new List<OrderStatus>();

        /// <summary>Можно ли загружать фото (флорист и администратор).</summary>
        public bool CanUploadPhoto { get; set; }
    }
}
