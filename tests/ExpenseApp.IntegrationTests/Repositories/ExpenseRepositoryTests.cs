using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using ExpenseApp.Infrastructure.Persistence;
using ExpenseApp.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ExpenseApp.IntegrationTests.Repositories;

public sealed class ExpenseRepositoryTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly ExpenseRepository _sut;

    public ExpenseRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;
        _context = new AppDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();
        _sut = new ExpenseRepository(_context);
    }

    [Fact]
    public async Task AddAsync_PersistsExpense()
    {
        var expense = MakeExpense();
        await _sut.AddAsync(expense);

        var saved = await _sut.GetByIdAsync(expense.Id);
        saved.Should().NotBeNull();
        saved!.EmployeeNumber.Should().Be(expense.EmployeeNumber);
    }

    [Fact]
    public async Task GetByEmployeeNumberAsync_ReturnsCorrectExpenses()
    {
        var e1 = MakeExpense("EMP100");
        var e2 = MakeExpense("EMP200");
        await _sut.AddAsync(e1);
        await _sut.AddAsync(e2);

        var result = await _sut.GetByEmployeeNumberAsync("EMP100");

        result.Should().ContainSingle(e => e.EmployeeNumber == "EMP100");
    }

    [Fact]
    public async Task ExistsByIdempotencyKeyAsync_ReturnsTrueForDuplicate()
    {
        var expense = MakeExpense();
        await _sut.AddAsync(expense);

        var exists = await _sut.ExistsByIdempotencyKeyAsync(expense.IdempotencyKey);
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task ExistsByIdempotencyKeyAsync_ReturnsFalseForUnknown()
    {
        var exists = await _sut.ExistsByIdempotencyKeyAsync(Guid.NewGuid());
        exists.Should().BeFalse();
    }

    private static Expense MakeExpense(string employeeNumber = "EMP001") => new Expense
    {
        Id = Guid.NewGuid(),
        EmployeeNumber = employeeNumber,
        ExpenseType = "TRAVEL",
        Amount = 15m,
        CurrencyCode = "USD",
        Date = DateOnly.FromDateTime(DateTime.Today),
        IdempotencyKey = Guid.NewGuid(),
        CreatedByUserOid = "test-oid",
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow
    };

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }
}
