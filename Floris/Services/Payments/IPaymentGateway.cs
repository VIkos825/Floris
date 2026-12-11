using Floris.Models;

namespace Floris.Services.Payments
{
    /// <summary>Запрос на списание денег (формат нашего приложения).</summary>
    /// <param name="Amount">Сумма в рублях.</param>
    /// <param name="Method">Способ оплаты.</param>
    /// <param name="Reference">Уникальный номер операции в нашей системе.</param>
    public sealed record PaymentGatewayRequest(decimal Amount, PaymentMethod Method, string Reference);

    /// <summary>Результат списания (формат нашего приложения).</summary>
    public sealed class PaymentGatewayResult
    {
        /// <summary>Прошёл ли платёж.</summary>
        public bool Succeeded { get; init; }

        /// <summary>Номер транзакции в платёжной системе.</summary>
        public string? TransactionId { get; init; }

        /// <summary>Причина отказа.</summary>
        public string? Error { get; init; }
    }

    /// <summary>Платёжный шлюз. Приложение работает только с этим интерфейсом, а не с конкретным банком.</summary>
    public interface IPaymentGateway
    {
        /// <summary>Списывает деньги с клиента.</summary>
        /// <param name="request">Данные платежа.</param>
        /// <param name="ct">Токен отмены запроса.</param>
        /// <returns>Результат платежа.</returns>
        Task<PaymentGatewayResult> ChargeAsync(PaymentGatewayRequest request, CancellationToken ct = default);
    }
}
