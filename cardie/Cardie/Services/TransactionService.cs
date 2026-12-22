using Cardie.Data;
using Cardie.DTOs;
using Cardie.Models;
using Microsoft.EntityFrameworkCore;

namespace Cardie.Services;

public class TransactionService(CardieDbContext db, IExchangeRateService exchangeRateService) : ITransactionService
{
    public async Task<Guid> CreateTransactionAsync(Guid cardId, CreateTransactionRequest request)
    {
        var cardExists = await db.Cards.AnyAsync(c => c.Id == cardId);
        if (!cardExists)
            throw new KeyNotFoundException($"Card {cardId} not found.");

        var transaction = new Transaction
        {
            CardId = cardId,
            Description = request.Description,
            TransactionDate = request.TransactionDate,
            Amount = request.Amount
        };

        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();
        return transaction.Id;
    }

    public async Task<TransactionResponse> GetTransactionAsync(Guid transactionId, string currency)
    {
        var transaction = await db.Transactions.FindAsync(transactionId)
            ?? throw new KeyNotFoundException($"Transaction {transactionId} not found.");

        var rate = await exchangeRateService.GetRateForTransactionDateAsync(currency, transaction.TransactionDate)
            ?? throw new InvalidOperationException(
                $"No exchange rate available for '{currency}' within 6 months of {transaction.TransactionDate:yyyy-MM-dd}.");

        var convertedAmount = Math.Round(transaction.Amount * rate.Rate, 2);

        return new TransactionResponse(
            Id: transaction.Id,
            Description: transaction.Description,
            TransactionDate: transaction.TransactionDate,
            OriginalAmountUsd: transaction.Amount,
            ExchangeRate: rate.Rate,
            ConvertedAmount: convertedAmount,
            TargetCurrency: currency);
    }
}
