using Floris.Models;

namespace Floris.Services.Payments
{
    /// <summary>
    /// Паттерн «Адаптер»: приводит интерфейс банка (<see cref="FakeBankClient"/>) к интерфейсу <see cref="IPaymentGateway"/>.
    /// Чтобы подключить настоящий банк, достаточно написать другой адаптер, остальной код не изменится.
    /// </summary>
    public class FakeBankPaymentAdapter : IPaymentGateway
    {
        private readonly FakeBankClient _bank;

        /// <summary>Создаёт адаптер.</summary>
        /// <param name="bank">Клиент банка.</param>
        public FakeBankPaymentAdapter(FakeBankClient bank)
        {
            _bank = bank;
        }

        /// <inheritdoc />
        public Task<PaymentGatewayResult> ChargeAsync(PaymentGatewayRequest request, CancellationToken ct = default)
        {
            var kopecks = (long)Math.Round(request.Amount * 100m, 0);
            var type = request.Method == PaymentMethod.Sbp ? "SBP" : "CARD";

            var response = _bank.MakePayment(request.Reference, kopecks, type);

            var result = new PaymentGatewayResult
            {
                Succeeded = response.Approved,
                TransactionId = response.Approved ? response.TransactionCode : null,
                Error = response.Approved ? null : response.DeclineReason
            };
            return Task.FromResult(result);
        }
    }
}
