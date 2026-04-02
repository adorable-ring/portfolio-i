using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Cardie.Services;

public class TreasuryExchangeRateService(
    HttpClient httpClient,
    ILogger<TreasuryExchangeRateService> logger) : IExchangeRateService
{
    private const string BaseUrl =
        "https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v1/accounting/od/rates_of_exchange";

    private const string Fields = "country_currency_desc,exchange_rate,record_date";

    public async Task<ExchangeRateResult?> GetRateForTransactionDateAsync(string currency, DateOnly transactionDate)
    {
        var earliest = transactionDate.AddMonths(-6);
        var url = $"{BaseUrl}?fields={Fields}" +
                  $"&filter=country_currency_desc:eq:{Uri.EscapeDataString(currency)}" +
                  $",record_date:lte:{transactionDate:yyyy-MM-dd}" +
                  $",record_date:gte:{earliest:yyyy-MM-dd}" +
                  $"&sort=-record_date&page[size]=1";

        return await FetchRateAsync(url, currency);
    }

    public async Task<ExchangeRateResult?> GetLatestRateAsync(string currency)
    {
        var url = $"{BaseUrl}?fields={Fields}" +
                  $"&filter=country_currency_desc:eq:{Uri.EscapeDataString(currency)}" +
                  $"&sort=-record_date&page[size]=1";

        return await FetchRateAsync(url, currency);
    }

    private async Task<ExchangeRateResult?> FetchRateAsync(string url, string currency)
    {
        try
        {
            var response = await httpClient.GetFromJsonAsync<TreasuryApiResponse>(url);
            var entry = response?.Data?.FirstOrDefault();

            if (entry is null) return null;
            if (!decimal.TryParse(entry.ExchangeRate, out var rate)) return null;
            if (!DateOnly.TryParse(entry.RecordDate, out var rateDate)) return null;

            return new ExchangeRateResult(currency, rate, rateDate);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to fetch exchange rate for {Currency}", currency);
            return null;
        }
    }

    private record TreasuryApiResponse(
        [property: JsonPropertyName("data")] List<TreasuryRateEntry>? Data);

    private record TreasuryRateEntry(
        [property: JsonPropertyName("country_currency_desc")] string CountryCurrencyDesc,
        [property: JsonPropertyName("exchange_rate")] string ExchangeRate,
        [property: JsonPropertyName("record_date")] string RecordDate);
}
