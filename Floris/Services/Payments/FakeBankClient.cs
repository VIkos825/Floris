namespace Floris.Services.Payments
{
    /// <summary>Ответ «банка» в его собственном формате.</summary>
    public class FakeBankResponse
    {
        /// <summary>Одобрена ли операция.</summary>
        public bool Approved { get; init; }

        /// <summary>Код транзакции банка.</summary>
        public string TransactionCode { get; init; } = string.Empty;

        /// <summary>Причина отказа.</summary>
        public string? DeclineReason { get; init; }
    }

    /// <summary>
    /// Имитация сторонней библиотеки банка со своим, неудобным для нас интерфейсом (сумма в копейках, текстовый тип оплаты).
    /// Настоящий банк в проект не подключён, поэтому все платежи одобряются.
    /// </summary>
    public class FakeBankClient
    {
        /// <summary>Проводит платёж.</summary>
        /// <param name="orderReference">Номер операции.</param>
        /// <param name="amountInKopecks">Сумма в копейках.</param>
        /// <param name="paymentType">Тип оплаты: «CARD» или «SBP».</param>
        /// <returns>Ответ банка.</returns>
        public FakeBankResponse MakePayment(string orderReference, long amountInKopecks, string paymentType)
        {
            if (amountInKopecks <= 0)
            {
                return new FakeBankResponse { Approved = false, DeclineReason = "Некорректная сумма платежа." };
            }

            return new FakeBankResponse
            {
                Approved = true,
                TransactionCode = $"FB-{paymentType}-{Guid.NewGuid():N}"
            };
        }
    }
}
