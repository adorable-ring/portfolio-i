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
public class CardServiceTests
{
    private readonly PostgreSqlFixture _fixture;

    public CardServiceTests(PostgreSqlFixture fixture) => _fixture = fixture;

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
    public async Task CreateCard_WithValidCreditLimit_ReturnsCardWithId()
    {
        using var db = CreateDb();
        var service = new CardService(db, new Mock<IExchangeRateService>().Object);
        var creditLimit = 1000m;

        var result = await service.CreateCardAsync(new CreateCardRequest(creditLimit));

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(creditLimit, result.CreditLimit);
    }

    [Fact]
    public async Task GetBalance_NoTransactions_ReturnsCreditLimitAsAvailableBalance()
    {
        using var db = CreateDb();
        var currency = "Australia-Dollar";
        var creditLimit = 1000m;
        var exchangeRate = 0.48m;
        var noTransactionValue = 0m;
        var rateDate = new DateOnly(2024, 9, 30);
        var expectedConvertedBalance = creditLimit * exchangeRate;

        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetLatestRateAsync(currency))
            .ReturnsAsync(new ExchangeRateResult(currency, exchangeRate, rateDate));

        var service = new CardService(db, exchangeRateSvc.Object);
        var card = await service.CreateCardAsync(new CreateCardRequest(creditLimit));

        var balance = await service.GetBalanceAsync(card.Id, currency);

        Assert.Equal(creditLimit, balance.AvailableBalanceUsd);
        Assert.Equal(noTransactionValue, balance.TotalTransactions);
        Assert.Equal(expectedConvertedBalance, balance.ConvertedBalance);
    }

    [Fact]
    public async Task GetBalance_WithTransactions_DeductsFromCreditLimit()
    {
        using var db = CreateDb();
        var currency = "Australia-Dollar";
        var creditLimit = 1000m;
        var transactionAmount = 250m;
        var rateDate = new DateOnly(2024, 9, 30);
        var transactionDate = new DateOnly(2024, 9, 15);
        var expectedAvailableBalance = creditLimit - transactionAmount;

        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetLatestRateAsync(It.IsAny<string>()))
            .ReturnsAsync(new ExchangeRateResult(currency, 1.0m, rateDate));

        var service = new CardService(db, exchangeRateSvc.Object);
        var card = await service.CreateCardAsync(new CreateCardRequest(creditLimit));

        db.Transactions.Add(new Transaction
        {
            CardId = card.Id,
            Description = "Bar Tab",
            TransactionDate = transactionDate,
            Amount = transactionAmount
        });
        await db.SaveChangesAsync();

        var balance = await service.GetBalanceAsync(card.Id, currency);

        Assert.Equal(expectedAvailableBalance, balance.AvailableBalanceUsd);
        Assert.Equal(transactionAmount, balance.TotalTransactions);
    }

    [Fact]
    public async Task GetBalance_WhenCardNotFound_ThrowsKeyNotFoundException()
    {
        using var db = CreateDb();
        var currency = "Australian-Dollar";
        var service = new CardService(db, new Mock<IExchangeRateService>().Object);
        var unknownCardId = Guid.NewGuid();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetBalanceAsync(unknownCardId, currency));
    }

    [Fact]
    public async Task GetBalance_WhenNoExchangeRate_ThrowsInvalidOperationException()
    {
        using var db = CreateDb();
        var creditLimit = 1000m;
        var unknownCurrency = "Unknown-Currency";

        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetLatestRateAsync(It.IsAny<string>()))
            .ReturnsAsync((ExchangeRateResult?)null);

        var service = new CardService(db, exchangeRateSvc.Object);
        var card = await service.CreateCardAsync(new CreateCardRequest(creditLimit));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetBalanceAsync(card.Id, unknownCurrency));
    }
}
