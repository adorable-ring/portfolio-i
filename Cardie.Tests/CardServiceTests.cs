using Xunit;
using Cardie.Data;
using Cardie.DTOs;
using Cardie.Models;
using Cardie.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Cardie.Tests;

public class CardServiceTests
{
    private static CardieDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<CardieDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task CreateCard_WithValidCreditLimit_ReturnsCardWithId()
    {
        using var db = CreateDb();
        var service = new CardService(db, new Mock<IExchangeRateService>().Object);

        var result = await service.CreateCardAsync(new CreateCardRequest(1000m));

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(1000m, result.CreditLimit);
    }

    [Fact]
    public async Task GetBalance_NoTransactions_ReturnsCreditLimitAsAvailableBalance()
    {
        using var db = CreateDb();
        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetLatestRateAsync("Euro Zone-Euro"))
            .ReturnsAsync(new ExchangeRateResult("Euro Zone-Euro", 0.92m, new DateOnly(2024, 9, 30)));

        var service = new CardService(db, exchangeRateSvc.Object);
        var card = await service.CreateCardAsync(new CreateCardRequest(1000m));

        var balance = await service.GetBalanceAsync(card.Id, "Euro Zone-Euro");

        Assert.Equal(1000m, balance.AvailableBalanceUsd);
        Assert.Equal(0m, balance.TotalTransactions);
        Assert.Equal(920m, balance.ConvertedBalance);
    }

    [Fact]
    public async Task GetBalance_WithTransactions_DeductsFromCreditLimit()
    {
        using var db = CreateDb();
        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetLatestRateAsync(It.IsAny<string>()))
            .ReturnsAsync(new ExchangeRateResult("Euro Zone-Euro", 1.0m, new DateOnly(2024, 9, 30)));

        var service = new CardService(db, exchangeRateSvc.Object);
        var card = await service.CreateCardAsync(new CreateCardRequest(1000m));

        db.Transactions.Add(new Transaction
        {
            CardId = card.Id,
            Description = "Coffee",
            TransactionDate = new DateOnly(2024, 1, 15),
            Amount = 250m
        });
        await db.SaveChangesAsync();

        var balance = await service.GetBalanceAsync(card.Id, "Euro Zone-Euro");

        Assert.Equal(750m, balance.AvailableBalanceUsd);
        Assert.Equal(250m, balance.TotalTransactions);
    }

    [Fact]
    public async Task GetBalance_WhenCardNotFound_ThrowsKeyNotFoundException()
    {
        using var db = CreateDb();
        var service = new CardService(db, new Mock<IExchangeRateService>().Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetBalanceAsync(Guid.NewGuid(), "Euro Zone-Euro"));
    }

    [Fact]
    public async Task GetBalance_WhenNoExchangeRate_ThrowsInvalidOperationException()
    {
        using var db = CreateDb();
        var exchangeRateSvc = new Mock<IExchangeRateService>();
        exchangeRateSvc.Setup(s => s.GetLatestRateAsync(It.IsAny<string>()))
            .ReturnsAsync((ExchangeRateResult?)null);

        var service = new CardService(db, exchangeRateSvc.Object);
        var card = await service.CreateCardAsync(new CreateCardRequest(1000m));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetBalanceAsync(card.Id, "Unknown-Currency"));
    }
}
