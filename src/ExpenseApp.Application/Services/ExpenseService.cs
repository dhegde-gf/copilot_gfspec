using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Interfaces;
using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ExpenseApp.Application.Services;

/// <summary>Application service for expense creation and retrieval.</summary>
public sealed class ExpenseService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IReceiptStorageService _receiptStorage;
    private readonly ID365ExpenseClient _d365Client;
    private readonly ReceiptValidator _receiptValidator;
    private readonly ILogger<ExpenseService> _logger;
    private readonly decimal _receiptThreshold;

    public ExpenseService(
        IExpenseRepository expenseRepository,
        IReceiptStorageService receiptStorage,
        ID365ExpenseClient d365Client,
        ReceiptValidator receiptValidator,
        IConfiguration configuration,
        ILogger<ExpenseService> logger)
    {
        _expenseRepository = expenseRepository;
        _receiptStorage = receiptStorage;
        _d365Client = d365Client;
        _receiptValidator = receiptValidator;
        _logger = logger;
        _receiptThreshold = configuration.GetValue<decimal>("ReceiptThreshold", 25.00m);
    }

    /// <summary>Creates a new expense. Returns the saved expense or throws on validation/duplicate failure.</summary>
    public async Task<(ExpenseResponse Expense, bool D365Synced)> CreateAsync(
        CreateExpenseRequest request,
        ReceiptFile? receipt,
        string userOid,
        CancellationToken cancellationToken = default)
    {
        var validationError = _receiptValidator.Validate(receipt, request.Amount, _receiptThreshold);
        if (validationError is not null)
            throw new ArgumentException(validationError, nameof(receipt));

        if (await _expenseRepository.ExistsByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken))
            throw new InvalidOperationException("An expense with this idempotency key already exists.");

        string? receiptKey = null;
        if (receipt is not null && receipt.SizeBytes > 0)
        {
            receiptKey = await _receiptStorage.UploadReceiptAsync(receipt.Content, receipt.ContentType, cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        var expense = new Expense
        {
            Id = Guid.NewGuid(),
            EmployeeNumber = request.EmployeeNumber,
            ExpenseType = request.ExpenseType,
            Amount = request.Amount,
            CurrencyCode = request.CurrencyCode,
            Date = request.Date,
            Description = request.Description,
            ReceiptStorageKey = receiptKey,
            IdempotencyKey = request.IdempotencyKey,
            CreatedByUserOid = userOid,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _expenseRepository.AddAsync(expense, cancellationToken);

        var d365Synced = false;
        try
        {
            var d365Request = new D365ExpenseRequest
            {
                EmployeeNumber = expense.EmployeeNumber,
                CategoryCode = expense.ExpenseType,
                Amount = expense.Amount,
                CurrencyCode = expense.CurrencyCode,
                Date = expense.Date,
                Description = expense.Description,
                IdempotencyKey = expense.IdempotencyKey
            };

            var recordId = await _d365Client.CreateExpenseAsync(d365Request, cancellationToken);
            expense.D365RecordId = recordId;
            expense.SyncStatus = ExpenseSyncStatus.D365Synced;
            expense.LastD365AttemptAt = DateTimeOffset.UtcNow;
            d365Synced = true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "D365 sync failed for expense {ExpenseId}; queuing for retry.", expense.Id);
            expense.SyncStatus = ExpenseSyncStatus.D365SyncPending;
            expense.FailureReason = ex.Message;
            expense.LastD365AttemptAt = DateTimeOffset.UtcNow;
        }

        expense.UpdatedAt = DateTimeOffset.UtcNow;
        await _expenseRepository.UpdateAsync(expense, cancellationToken);

        return (MapToResponse(expense), d365Synced);
    }

    /// <summary>Returns paginated expenses for the given employee OID, newest first.</summary>
    public async Task<IReadOnlyList<ExpenseResponse>> GetByUserAsync(
        string userOid,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var all = await _expenseRepository.GetByEmployeeNumberAsync(userOid, cancellationToken);
        return all
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToResponse)
            .ToList();
    }

    private static ExpenseResponse MapToResponse(Expense expense) => new()
    {
        Id = expense.Id,
        EmployeeNumber = expense.EmployeeNumber,
        ExpenseType = expense.ExpenseType,
        Amount = expense.Amount,
        CurrencyCode = expense.CurrencyCode,
        Date = expense.Date,
        Description = expense.Description,
        ReceiptStorageKey = expense.ReceiptStorageKey,
        SyncStatus = expense.SyncStatus,
        D365RecordId = expense.D365RecordId,
        ApprovalStatus = expense.ApprovalStatus,
        CreatedAt = expense.CreatedAt,
        UpdatedAt = expense.UpdatedAt,
        FailureReason = expense.FailureReason,
        LastD365AttemptAt = expense.LastD365AttemptAt
    };
}
