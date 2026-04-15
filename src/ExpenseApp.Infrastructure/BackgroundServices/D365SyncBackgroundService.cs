using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Interfaces;
using ExpenseApp.Domain.Enums;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ExpenseApp.Infrastructure.BackgroundServices;

/// <summary>Background service that periodically retries failed D365 expense sync operations.</summary>
internal sealed class D365SyncBackgroundService : BackgroundService
{
    private const int MaxRetryAttempts = 5;
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<D365SyncBackgroundService> _logger;

    public D365SyncBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<D365SyncBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Period);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await ProcessPendingSyncsAsync(stoppingToken);
        }
    }

    private async Task ProcessPendingSyncsAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var expenseRepo = scope.ServiceProvider.GetRequiredService<IExpenseRepository>();
        var d365Client = scope.ServiceProvider.GetRequiredService<ID365ExpenseClient>();
        var telemetry = scope.ServiceProvider.GetService<TelemetryClient>();

        var pendingExpenses = await expenseRepo.GetByStatusAsync(ExpenseSyncStatus.D365SyncPending, cancellationToken);

        foreach (var expense in pendingExpenses)
        {
            try
            {
                var request = new D365ExpenseRequest
                {
                    EmployeeNumber = expense.EmployeeNumber,
                    CategoryCode = expense.ExpenseType,
                    Amount = expense.Amount,
                    CurrencyCode = expense.CurrencyCode,
                    Date = expense.Date,
                    Description = expense.Description,
                    IdempotencyKey = expense.IdempotencyKey
                };

                var recordId = await d365Client.CreateExpenseAsync(request, cancellationToken);
                expense.D365RecordId = recordId;
                expense.SyncStatus = ExpenseSyncStatus.D365Synced;
                expense.FailureReason = null;
                expense.LastD365AttemptAt = DateTimeOffset.UtcNow;
                expense.UpdatedAt = DateTimeOffset.UtcNow;
                await expenseRepo.UpdateAsync(expense, cancellationToken);
                _logger.LogInformation("D365 sync succeeded for expense {ExpenseId}.", expense.Id);
            }
            catch (Exception ex)
            {
                expense.FailureReason = ex.Message;
                expense.LastD365AttemptAt = DateTimeOffset.UtcNow;
                expense.UpdatedAt = DateTimeOffset.UtcNow;
                expense.SyncStatus = ExpenseSyncStatus.D365SyncFailed;
                _logger.LogError(ex, "D365 sync permanently failed for expense {ExpenseId}.", expense.Id);
                telemetry?.TrackEvent("D365_SYNC_FAILED", new Dictionary<string, string>
                {
                    ["ExpenseId"] = expense.Id.ToString(),
                    ["EmployeeNumber"] = expense.EmployeeNumber,
                    ["FailureReason"] = ex.Message
                });
                await expenseRepo.UpdateAsync(expense, cancellationToken);
            }
        }
    }
}
