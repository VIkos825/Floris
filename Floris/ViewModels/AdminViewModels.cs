using System.ComponentModel.DataAnnotations;
using Floris.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Floris.ViewModels
{
    /// <summary>Строка списка товаров в админ-панели.</summary>
    public class AdminProductListItem
    {
        /// <summary>Идентификатор товара.</summary>
        public int Id { get; set; }

        /// <summary>Название.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Название категории.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Тип товара.</summary>
        public ProductType Type { get; set; }

        /// <summary>Базовая цена.</summary>
        public decimal BasePrice { get; set; }

        /// <summary>Продаётся ли товар.</summary>
        public bool IsAvailable { get; set; }
    }

    /// <summary>Категория для выпадающего списка.</summary>
    /// <param name="Id">Идентификатор категории.</param>
    /// <param name="Name">Название с родителем, например «Букеты / Монобукеты».</param>
    public sealed record CategoryOption(int Id, string Name);

    /// <summary>Данные формы товара.</summary>
    public class ProductFormViewModel
    {
        /// <summary>Идентификатор товара (0 для нового).</summary>
        public int Id { get; set; }

        /// <summary>Название.</summary>
        [Required(ErrorMessage = "Введите название")]
        [StringLength(200, ErrorMessage = "Не более 200 символов")]
        [Display(Name = "Название")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Описание и состав.</summary>
        [StringLength(2000, ErrorMessage = "Не более 2000 символов")]
        [Display(Name = "Описание")]
        public string? Description { get; set; }

        /// <summary>Категория.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "Выберите категорию")]
        [Display(Name = "Категория")]
        public int CategoryId { get; set; }

        /// <summary>Тип товара.</summary>
        [Display(Name = "Тип")]
        public ProductType Type { get; set; } = ProductType.Bouquet;

        /// <summary>Базовая цена в целых рублях.</summary>
        [Range(1, 1000000, ErrorMessage = "Цена должна быть от 1 до 1 000 000 ₽")]
        [Display(Name = "Цена, ₽")]
        public int BasePrice { get; set; }

        /// <summary>Срок хранения в днях.</summary>
        [Range(1, 365, ErrorMessage = "От 1 до 365 дней")]
        [Display(Name = "Срок хранения, дней")]
        public int ShelfLifeDays { get; set; } = 3;

        /// <summary>Продаётся ли товар.</summary>
        [Display(Name = "Продаётся")]
        public bool IsAvailable { get; set; } = true;

        /// <summary>Адрес текущего фото (заполняется сервером).</summary>
        public string? PhotoUrl { get; set; }

        /// <summary>Категории для выбора (заполняются сервером, из формы не приходят).</summary>
        [BindNever]
        [ValidateNever]
        public IReadOnlyList<CategoryOption> Categories { get; set; } = new List<CategoryOption>();
    }

    /// <summary>Строка таблицы остатков магазина.</summary>
    public class StockRowViewModel
    {
        /// <summary>Идентификатор товара.</summary>
        public int ProductId { get; set; }

        /// <summary>Название товара.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Продаётся ли товар.</summary>
        public bool IsAvailable { get; set; }

        /// <summary>Общий остаток в магазине.</summary>
        public int Quantity { get; set; }
    }

    /// <summary>Данные страницы остатков.</summary>
    public class StockPageViewModel
    {
        /// <summary>Выбранный магазин.</summary>
        public Store Store { get; set; } = null!;

        /// <summary>Все активные магазины для переключателя.</summary>
        public IReadOnlyList<Store> Stores { get; set; } = new List<Store>();

        /// <summary>Остатки товаров.</summary>
        public IReadOnlyList<StockRowViewModel> Rows { get; set; } = new List<StockRowViewModel>();
    }
}
