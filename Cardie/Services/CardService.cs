using Cardie.Data;
using Cardie.DTOs;
using Cardie.Models;
using Microsoft.EntityFrameworkCore;

namespace Cardie.Services;

public class CardService(CardieDbContext db, IExchangeRateService exchangeRateService) : ICardService
{
    public async Task<CardResponse> CreateCardAsync(CreateCardRequest request)
    {
        var card = new Card { CreditLimit = request.CreditLimit };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        return new CardResponse(card.Id, card.CreditLimit);
    }

    public async Task<BalanceResponse> GetBalanceAsync(Guid cardId, string currency)
    {
        var card = await db.Cards
            .Include(c => c.Transactions)
            .FirstOrDefaultAsync(c => c.Id == cardId)
            ?? throw new KeyNotFoundException($"Card {cardId} not found.");

        var totalTransactions = card.Transactions.Sum(t => t.Amount);
        var availableBalance = card.CreditLimit - totalTransactions;

        var rate = await exchangeRateService.GetLatestRateAsync(currency)
            ?? throw new InvalidOperationException(
                $"No exchange rate available for currency '{currency}'.");

        var convertedBalance = Math.Round(availableBalance * rate.Rate, 2);

        return new BalanceResponse(
            CardId: card.Id,
            CreditLimit: card.CreditLimit,
            TotalTransactions: totalTransactions,
            AvailableBalanceUsd: availableBalance,
            ExchangeRate: rate.Rate,
            ConvertedBalance: convertedBalance,
            TargetCurrency: currency);
    }
}
