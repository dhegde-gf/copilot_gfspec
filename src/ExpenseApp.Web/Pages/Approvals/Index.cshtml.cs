using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ExpenseApp.Web.Pages.Approvals;

[Authorize(Policy = "Expense.Approve")]
public sealed class IndexModel : PageModel
{
    private readonly ApprovalService _approvalService;

    public IndexModel(ApprovalService approvalService)
    {
        _approvalService = approvalService;
    }

    public IReadOnlyList<ExpenseResponse> PendingExpenses { get; private set; } = Array.Empty<ExpenseResponse>();
    public string? Message { get; private set; }
    public bool IsError { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        PendingExpenses = await _approvalService.GetPendingAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        var oid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        try
        {
            await _approvalService.ApproveAsync(id, oid, "Expense.Approve", cancellationToken);
            Message = "Expense approved successfully.";
        }
        catch (KeyNotFoundException)
        {
            Message = "Expense not found.";
            IsError = true;
        }
        PendingExpenses = await _approvalService.GetPendingAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostRejectAsync(Guid id, string? rejectionReason, CancellationToken cancellationToken)
    {
        var oid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        try
        {
            await _approvalService.RejectAsync(id, oid, "Expense.Approve", rejectionReason, cancellationToken);
            Message = "Expense rejected.";
        }
        catch (KeyNotFoundException)
        {
            Message = "Expense not found.";
            IsError = true;
        }
        PendingExpenses = await _approvalService.GetPendingAsync(cancellationToken);
        return Page();
    }
}
