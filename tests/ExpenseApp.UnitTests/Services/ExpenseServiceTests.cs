using System.Net.Http;
using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Interfaces;
using ExpenseApp.Application.Services;
using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace ExpenseApp.UnitTests.Services;

public sealed class ExpenseServiceTests
{
    private readonly IExpenseRepository _expenseRepo = Substitute.For<IExpenseRepository>();
    private readonly IReceiptStorageService _receiptStorage = Substitute.For<IReceiptStorageService>();
    private readonly ID365ExpenseClient _d365Client = Substitute.For<ID365ExpenseClient>();
    private readonly ReceiptValidator _validator = new();
    private readonly IConfiguration _config;
    private readonly ExpenseService _sut;

    public ExpenseServiceTests()
    {
        var inMemorySettings = new Dictionary<string, string?> { ["ReceiptThreshold"] = "25.00" };
        _config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();
        _sut = new ExpenseService(_expenseRepo, _receiptStorage, _d365Client, _validator, _config,
            NullLogger<ExpenseService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_HappyPath_SavesToDbAndCallsD365()
    {
        // Arrange
        _expenseRepo.ExistsByIdempotencyKeyAsync(Arg.Any<Guid>()).Returns(false);
        _d365Client.CreateExpenseAsync(Arg.Any<D365ExpenseRequest>()).Returns("D365-001");

        var request = MakeRequest();

        // Act
        var (expense, d365Synced) = await _sut.CreateAsync(request, null, "user-oid-1");

        // Assert
        d365Synced.Should().BeTrue();
        expense.D365RecordId.Should().Be("D365-001");
        expense.SyncStatus.Should().Be(ExpenseSyncStatus.D365Synced);
        await _expenseRepo.Received(1).UpdateAsync(Arg.Any<Expense>());
    }

    [Fact]
    public async Task CreateAsync_ReceiptRequired_ThrowsWhenMissingAboveThreshold()
    {
        // Arrange
        _expenseRepo.ExistsByIdempotencyKeyAsync(Arg.Any<Guid>()).Returns(false);
        var request = new CreateExpenseRequest
        {
            EmployeeNumber = "EMP001",
            ExpenseType = "TRAVEL",
            Amount = 100m,
            CurrencyCode = "USD",
            Date = DateOnly.FromDateTime(DateTime.Today),
            IdempotencyKey = Guid.NewGuid()
        };

        // Act & Assert
        await _sut.Invoking(s => s.CreateAsync(request, null, "user-oid"))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("*receipt*");
    }

    [Fact]
    public async Task CreateAsync_D365Fails_SetsD365SyncPending()
    {
        // Arrange
        _expenseRepo.ExistsByIdempotencyKeyAsync(Arg.Any<Guid>()).Returns(false);
        _d365Client.CreateExpenseAsync(Arg.Any<D365ExpenseRequest>())
            .ThrowsAsync(new HttpRequestException("D365 unavailable"));

        var request = MakeRequest();

        // Act
        var (expense, d365Synced) = await _sut.CreateAsync(request, null, "user-oid");

        // Assert
        d365Synced.Should().BeFalse();
        expense.SyncStatus.Should().Be(ExpenseSyncStatus.D365SyncPending);
        expense.FailureReason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task CreateAsync_DuplicateIdempotencyKey_ThrowsInvalidOperationException()
    {
        // Arrange
        _expenseRepo.ExistsByIdempotencyKeyAsync(Arg.Any<Guid>()).Returns(true);

        // Act & Assert
        await _sut.Invoking(s => s.CreateAsync(MakeRequest(), null, "user-oid"))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*idempotency key*");
    }

    [Fact]
    public async Task GetByUserAsync_ReturnsExpenses_NewestFirst()
    {
        var old = MakeExpense(DateTimeOffset.UtcNow.AddDays(-5));
        var newer = MakeExpense(DateTimeOffset.UtcNow.AddDays(-1));
        _expenseRepo.GetByEmployeeNumberAsync(Arg.Any<string>()).Returns(new List<Expense> { newer, old });

        var result = await _sut.GetByUserAsync("user-oid");

        result.Should().HaveCount(2);
        result[0].CreatedAt.Should().BeAfter(result[1].CreatedAt);
    }

    [Fact]
    public async Task GetByUserAsync_EmptyList_ReturnsEmpty()
    {
        _expenseRepo.GetByEmployeeNumberAsync(Arg.Any<string>()).Returns(new List<Expense>());

        var result = await _sut.GetByUserAsync("user-oid");

        result.Should().BeEmpty();
    }

    private static CreateExpenseRequest MakeRequest(decimal amount = 10m) => new CreateExpenseRequest
    {
        EmployeeNumber = "EMP001",
        ExpenseType = "TRAVEL",
        Amount = amount,
        CurrencyCode = "USD",
        Date = DateOnly.FromDateTime(DateTime.Today),
        IdempotencyKey = Guid.NewGuid()
    };

    private static Expense MakeExpense(DateTimeOffset createdAt) => new Expense
    {
        Id = Guid.NewGuid(),
        EmployeeNumber = "EMP001",
        ExpenseType = "TRAVEL",
        Amount = 10m,
        CurrencyCode = "USD",
        Date = DateOnly.FromDateTime(DateTime.Today),
        IdempotencyKey = Guid.NewGuid(),
        CreatedByUserOid = "user-oid",
        CreatedAt = createdAt,
        UpdatedAt = createdAt
    };
}
