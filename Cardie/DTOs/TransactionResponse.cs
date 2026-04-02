namespace Cardie.DTOs;

public record TransactionResponse(
    Guid Id,
    string Description,
    DateOnly TransactionDate,
    decimal OriginalAmountUsd,
    decimal ExchangeRate,
    decimal ConvertedAmount,
    string TargetCurrency);
