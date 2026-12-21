using Floris.Models;
using Floris.Services;
using Floris.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Floris.Controllers
{
    /// <summary>Админ-панель: товары и остатки.</summary>
    [Authorize(Roles = RoleNames.Admin)]
    public class AdminController : Controller
    {
        private readonly IAdminCatalogService _catalog;
        private readonly IStoreService _stores;

        /// <summary>Создаёт контроллер.</summary>
        /// <param name="catalog">Сервис управления каталогом.</param>
        /// <param name="stores">Сервис магазинов.</param>
        public AdminController(IAdminCatalogService catalog, IStoreService stores)
        {
            _catalog = catalog;
            _stores = stores;
        }

        /// <summary>Список товаров.</summary>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница списка товаров.</returns>
        [HttpGet]
        public async Task<IActionResult> Products(CancellationToken ct)
        {
            return View(await _catalog.GetProductsAsync(ct));
        }

        /// <summary>Форма товара (новый или существующий).</summary>
        /// <param name="id">Идентификатор товара; без него открывается форма нового товара.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Форма или 404.</returns>
        [HttpGet]
        public async Task<IActionResult> Product(int? id, CancellationToken ct)
        {
            var model = await _catalog.GetProductFormAsync(id ?? 0, ct);
            if (model == null) return NotFound();
            return View(model);
        }

        /// <summary>Сохраняет товар.</summary>
        /// <param name="model">Данные формы.</param>
        /// <param name="photo">Загруженное фото (необязательно).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход к списку или форма с ошибками.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Product(ProductFormViewModel model, IFormFile? photo, CancellationToken ct)
        {
            if (ModelState.IsValid)
            {
                var result = await _catalog.SaveProductAsync(model, photo, ct);
                if (result.Succeeded)
                {
                    TempData["FlashSuccess"] = result.Message;
                    return RedirectToAction(nameof(Products));
                }
                ModelState.AddModelError(string.Empty, result.Message ?? "Не удалось сохранить товар.");
            }

            await _catalog.FillCategoriesAsync(model, ct);
            return View(model);
        }

        /// <summary>Скрывает товар из каталога или возвращает его.</summary>
        /// <param name="id">Идентификатор товара.</param>
        /// <param name="isAvailable">Новое значение.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход к списку.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetAvailability(int id, bool isAvailable, CancellationToken ct)
        {
            var result = await _catalog.SetAvailabilityAsync(id, isAvailable, ct);
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
            return RedirectToAction(nameof(Products));
        }

        /// <summary>Остатки товаров в магазине.</summary>
        /// <param name="storeId">Идентификатор магазина (по умолчанию — первый).</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Страница остатков.</returns>
        [HttpGet]
        public async Task<IActionResult> Stock(int? storeId, CancellationToken ct)
        {
            var stores = (await _stores.GetCitiesWithStoresAsync(ct)).SelectMany(c => c.Stores).ToList();
            var store = stores.FirstOrDefault(s => s.Id == storeId) ?? stores.FirstOrDefault();
            if (store == null) return NotFound();

            return View(new StockPageViewModel
            {
                Store = store,
                Stores = stores,
                Rows = await _catalog.GetStockAsync(store.Id, ct)
            });
        }

        /// <summary>Оформляет поступление товара в магазин.</summary>
        /// <param name="storeId">Идентификатор магазина.</param>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="quantity">Количество.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Переход к остаткам магазина.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStock(int storeId, int productId, int quantity, CancellationToken ct)
        {
            var result = await _catalog.AddStockAsync(storeId, productId, quantity, ct);
            TempData[result.Succeeded ? "FlashSuccess" : "FlashError"] = result.Message;
            return RedirectToAction(nameof(Stock), new { storeId });
        }
    }
}
