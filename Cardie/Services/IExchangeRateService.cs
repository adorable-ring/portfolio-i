namespace Cardie.Services;

public record ExchangeRateResult(string Currency, decimal Rate, DateOnly RateDate);

public interface IExchangeRateService
{
    /// <summary>
    /// Returns the exchange rate for <paramref name="currency"/> dated on or before
    /// <paramref name="transactionDate"/> and within the prior 6 months.
    /// Returns <c>null</c> if no rate exists in that window.
    /// </summary>
    Task<ExchangeRateResult?> GetRateForTransactionDateAsync(string currency, DateOnly transactionDate);

    /// <summary>
    /// Returns the latest available exchange rate for <paramref name="currency"/>.
    /// Returns <c>null</c> if the currency is not supported.
    /// </summary>
    Task<ExchangeRateResult?> GetLatestRateAsync(string currency);
}
