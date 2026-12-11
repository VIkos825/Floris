using Floris.Models;

namespace Floris.Services
{
    /// <summary>Расчёт стоимости доставки.</summary>
    public static class DeliveryCostCalculator
    {
        /// <summary>Считает стоимость доставки: самовывоз бесплатен, доставка бесплатна от порога, плюс наценка слота.</summary>
        /// <param name="method">Способ получения.</param>
        /// <param name="subtotal">Сумма товаров.</param>
        /// <param name="flatRate">Фиксированная стоимость доставки магазина.</param>
        /// <param name="freeAbove">Сумма заказа, с которой доставка бесплатна.</param>
        /// <param name="slotSurcharge">Наценка выбранного временного слота.</param>
        /// <returns>Стоимость доставки в рублях.</returns>
        public static decimal Calculate(DeliveryMethod method, decimal subtotal, decimal flatRate,
                                        decimal freeAbove, decimal slotSurcharge)
        {
            if (method == DeliveryMethod.Pickup)
            {
                return 0m;
            }

            var baseCost = subtotal >= freeAbove ? 0m : flatRate;
            return baseCost + slotSurcharge;
        }
    }
}
