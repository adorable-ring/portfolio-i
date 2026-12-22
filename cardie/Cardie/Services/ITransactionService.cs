using Cardie.DTOs;

namespace Cardie.Services;

public interface ITransactionService
{
    Task<Guid> CreateTransactionAsync(Guid cardId, CreateTransactionRequest request);
    Task<TransactionResponse> GetTransactionAsync(Guid transactionId, string currency);
}
