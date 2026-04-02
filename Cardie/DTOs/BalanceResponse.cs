namespace Cardie.DTOs;

public record BalanceResponse(
    Guid CardId,
    decimal CreditLimit,
    decimal TotalTransactions,
    decimal AvailableBalanceUsd,
    decimal ExchangeRate,
    decimal ConvertedBalance,
    string TargetCurrency);
