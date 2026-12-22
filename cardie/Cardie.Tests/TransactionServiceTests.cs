using Xunit;
using Cardie.Data;
using Cardie.DTOs;
using Cardie.Models;
using Cardie.Services;
using Microsoft.EntityFrameworkCore;
using Moq;
using Npgsql;

namespace Cardie.Tests;

[Collection("PostgreSQL")]
public class TransactionServiceTests
{
    private readonly PostgreSqlFixture _fixture;

    public TransactionServiceTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private CardieDbContext CreateDb()
    {
        var connStr = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString)
        {
            Database = $"test_{Guid.NewGuid():N}"
        }.ConnectionString;

        var db = new CardieDbContext(new DbContextOptionsBuilder<CardieDbContext>()
            .UseNpgsql(connStr)
            .Options);
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public async Task CreateTransaction_WithValidCard_ReturnsNonEmptyId()
    {
        using var db = CreateDb();
        var creditLimit = 1000m;
        var description = "Groceries";
        var transactionDate = new DateOnly(2024, 6, 15);
        var amount = 85.50m;

        var card = new Card { CreditLimit = creditLimit };
        db.Cards.Add(card);
        await db.SaveChangesAsync();

        var service = new TransactionService(db, new Mock<IExchangeRateService>().Object);

        var id = await service.CreateTransactionAsync(card.Id,
            new CreateTransactionRequest(description, transactionDate, amount));

        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public async Task CreateTransaction_WhenCardNotFound_ThrowsKeyNotFoundException()
    {
        using var db = CreateDb();
        var unknownCardId = Guid.NewGuid();
        var description = "Groceries";
        var transactionDate = new DateOnly(2024, 6, 15);
        var amount = 85.50m;

        var service = new TransactionService(db, new Mock<IExchangeRateService>().Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.CreateTransactionAsync(unknownCardId,
                new CreateTransactionRequest(description, transactionDate, amount)));
    }

    [Fact]
    public async Task GetTransaction_WithValidRate_ReturnsConvertedTransaction()
    {
        using var db = CreateDb();
        var currency = "Australia-Dollar";
        var creditLimit = 1000m;
        var description = "Scarf";
        var transactionDate = new DateOnly(2024, 6, 15);
        var amount = 100m;
        var exchangeRate = 0.48m;
        var rateDate = new DateOnly(2024, 6, 30);
        var expectedConvertedAmount = amount * exchangeRate;

        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetRateForTransactionDateAsync(currency, transactionDate))
            .ReturnsAsync(new ExchangeRateResult(currency, exchangeRate, rateDate));

        var card = new Card { CreditLimit = creditLimit };
        db.Cards.Add(card);
        var transaction = new Transaction
        {
            CardId = card.Id,
            Description = description,
            TransactionDate = transactionDate,
            Amount = amount
        };
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();

        var service = new TransactionService(db, exchangeRateSvc.Object);
        var result = await service.GetTransactionAsync(transaction.Id, currency);

        Assert.Equal(transaction.Id, result.Id);
        Assert.Equal(description, result.Description);
        Assert.Equal(amount, result.OriginalAmountUsd);
        Assert.Equal(exchangeRate, result.ExchangeRate);
        Assert.Equal(expectedConvertedAmount, result.ConvertedAmount);
    }

    [Fact]
    public async Task GetTransaction_WhenNoRateAvailable_ThrowsInvalidOperationException()
    {
        using var db = CreateDb();
        var currency = "Australia-Dollar";
        var creditLimit = 1000m;
        var amount = 100m;
        var transactionDate = new DateOnly(1992, 2, 10);

        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetRateForTransactionDateAsync(It.IsAny<string>(), It.IsAny<DateOnly>()))
            .ReturnsAsync((ExchangeRateResult?)null);

        var card = new Card { CreditLimit = creditLimit };
        db.Cards.Add(card);
        var transaction = new Transaction
        {
            CardId = card.Id,
            Description = "Old charge",
            TransactionDate = transactionDate,
            Amount = amount
        };
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();

        var service = new TransactionService(db, exchangeRateSvc.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetTransactionAsync(transaction.Id, currency));
    }

    [Fact]
    public async Task GetTransaction_WhenTransactionNotFound_ThrowsKeyNotFoundException()
    {
        using var db = CreateDb();
        var unknownTransactionId = Guid.NewGuid();
        var currency = "Australia-Dollar";

        var service = new TransactionService(db, new Mock<IExchangeRateService>().Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetTransactionAsync(unknownTransactionId, currency));
    }
}
