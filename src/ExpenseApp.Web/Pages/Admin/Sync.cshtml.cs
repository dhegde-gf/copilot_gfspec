using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ExpenseApp.Web.Pages.Admin;

[Authorize(Policy = "Expense.Admin")]
public sealed class SyncModel : PageModel
{
    private readonly AdminSyncService _adminSyncService;

    public SyncModel(AdminSyncService adminSyncService)
    {
        _adminSyncService = adminSyncService;
    }

    public IReadOnlyList<ExpenseResponse> FailedExpenses { get; private set; } = Array.Empty<ExpenseResponse>();
    public string? Message { get; private set; }
    public bool IsError { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        FailedExpenses = await _adminSyncService.GetFailedAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostRetryAsync(Guid id, CancellationToken cancellationToken)
    {
        var adminOid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        try
        {
            await _adminSyncService.RetrySyncAsync(id, adminOid, cancellationToken);
            Message = $"Re-sync triggered for expense {id}.";
        }
        catch (KeyNotFoundException)
        {
            Message = "Expense not found.";
            IsError = true;
        }
        catch (InvalidOperationException ex)
        {
            Message = ex.Message;
            IsError = true;
        }
        FailedExpenses = await _adminSyncService.GetFailedAsync(cancellationToken);
        return Page();
    }
}
