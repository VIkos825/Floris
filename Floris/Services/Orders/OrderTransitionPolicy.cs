using Floris.Models;

namespace Floris.Services.Orders
{
    /// <summary>
    /// Права ролей на смену статуса заказа. Эта проверка дополняет паттерн «Состояние»:
    /// состояние говорит, какие переходы возможны вообще, а политика — какие из них разрешены конкретной роли.
    /// </summary>
    public static class OrderTransitionPolicy
    {
        /// <summary>Проверяет, может ли роль перевести заказ в целевой статус.</summary>
        /// <param name="role">Имя роли (см. <see cref="RoleNames"/>).</param>
        /// <param name="target">Статус, в который переводят заказ.</param>
        /// <param name="method">Способ получения заказа.</param>
        /// <returns>true, если роли это разрешено.</returns>
        public static bool IsAllowed(string role, OrderStatus target, DeliveryMethod method)
        {
            switch (role)
            {
                case RoleNames.Admin:
                    return true;

                case RoleNames.Florist:
                    // Флорист подтверждает, собирает, отмечает готовность и выдаёт заказ при самовывозе.
                    return target is OrderStatus.Confirmed or OrderStatus.Assembling or OrderStatus.Ready or OrderStatus.Cancelled
                           || (target == OrderStatus.Delivered && method == DeliveryMethod.Pickup);

                case RoleNames.Courier:
                    // Курьер работает только с доставкой: берёт заказ в путь и вручает.
                    return method == DeliveryMethod.Delivery
                           && target is OrderStatus.Delivering or OrderStatus.Delivered;

                default:
                    return false;
            }
        }
    }
}
