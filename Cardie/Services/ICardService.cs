using Cardie.DTOs;

namespace Cardie.Services;

public interface ICardService
{
    Task<CardResponse> CreateCardAsync(CreateCardRequest request);
    Task<BalanceResponse> GetBalanceAsync(Guid cardId, string currency);
}
