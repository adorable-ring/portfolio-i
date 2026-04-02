namespace Cardie.DTOs;

public record CreateTransactionRequest(
    string Description,
    DateOnly TransactionDate,
    decimal Amount);
