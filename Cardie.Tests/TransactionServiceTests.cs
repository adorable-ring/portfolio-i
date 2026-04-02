using Xunit;
using Cardie.Data;
using Cardie.DTOs;
using Cardie.Models;
using Cardie.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Cardie.Tests;

public class TransactionServiceTests
{
    private static CardieDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<CardieDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task CreateTransaction_WithValidCard_ReturnsNonEmptyId()
    {
        using var db = CreateDb();
        var card = new Card { CreditLimit = 1000m };
        db.Cards.Add(card);
        await db.SaveChangesAsync();

        var service = new TransactionService(db, new Mock<IExchangeRateService>().Object);

        var id = await service.CreateTransactionAsync(card.Id,
            new CreateTransactionRequest("Groceries", new DateOnly(2024, 6, 15), 85.50m));

        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public async Task CreateTransaction_WhenCardNotFound_ThrowsKeyNotFoundException()
    {
        using var db = CreateDb();
        var service = new TransactionService(db, new Mock<IExchangeRateService>().Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.CreateTransactionAsync(Guid.NewGuid(),
                new CreateTransactionRequest("Groceries", new DateOnly(2024, 6, 15), 85.50m)));
    }

    [Fact]
    public async Task GetTransaction_WithValidRate_ReturnsConvertedTransaction()
    {
        using var db = CreateDb();
        var transactionDate = new DateOnly(2024, 6, 15);

        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetRateForTransactionDateAsync("Euro Zone-Euro", transactionDate))
            .ReturnsAsync(new ExchangeRateResult("Euro Zone-Euro", 0.92m, new DateOnly(2024, 6, 30)));

        var card = new Card { CreditLimit = 1000m };
        db.Cards.Add(card);
        var transaction = new Transaction
        {
            CardId = card.Id,
            Description = "Dinner",
            TransactionDate = transactionDate,
            Amount = 100m
        };
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();

        var service = new TransactionService(db, exchangeRateSvc.Object);
        var result = await service.GetTransactionAsync(transaction.Id, "Euro Zone-Euro");

        Assert.Equal(transaction.Id, result.Id);
        Assert.Equal("Dinner", result.Description);
        Assert.Equal(100m, result.OriginalAmountUsd);
        Assert.Equal(0.92m, result.ExchangeRate);
        Assert.Equal(92.00m, result.ConvertedAmount);
    }

    [Fact]
    public async Task GetTransaction_WhenNoRateAvailable_ThrowsInvalidOperationException()
    {
        using var db = CreateDb();
        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetRateForTransactionDateAsync(It.IsAny<string>(), It.IsAny<DateOnly>()))
            .ReturnsAsync((ExchangeRateResult?)null);

        var card = new Card { CreditLimit = 1000m };
        db.Cards.Add(card);
        var transaction = new Transaction
        {
            CardId = card.Id,
            Description = "Old charge",
            TransactionDate = new DateOnly(2020, 1, 1),
            Amount = 100m
        };
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();

        var service = new TransactionService(db, exchangeRateSvc.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetTransactionAsync(transaction.Id, "Euro Zone-Euro"));
    }

    [Fact]
    public async Task GetTransaction_WhenTransactionNotFound_ThrowsKeyNotFoundException()
    {
        using var db = CreateDb();
        var service = new TransactionService(db, new Mock<IExchangeRateService>().Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetTransactionAsync(Guid.NewGuid(), "Euro Zone-Euro"));
    }
}
