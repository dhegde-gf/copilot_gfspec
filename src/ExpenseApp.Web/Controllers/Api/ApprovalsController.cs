using System.Security.Claims;
using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseApp.Web.Controllers.Api;

/// <summary>API controller for approver workflow actions.</summary>
[ApiController]
[Route("api/approvals")]
[Authorize(Policy = "Expense.Approve")]
public sealed class ApprovalsController : ControllerBase
{
    private readonly ApprovalService _approvalService;

    public ApprovalsController(ApprovalService approvalService)
    {
        _approvalService = approvalService;
    }

    /// <summary>Returns all expenses pending approval.</summary>
    [HttpGet]
    public async Task<IActionResult> GetPendingAsync(CancellationToken cancellationToken)
    {
        var pending = await _approvalService.GetPendingAsync(cancellationToken);
        return Ok(pending);
    }

    /// <summary>Approves the specified expense.</summary>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        var oid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var role = "Expense.Approve";
        try
        {
            await _approvalService.ApproveAsync(id, oid, role, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Rejects the specified expense with an optional reason.</summary>
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectAsync(Guid id, [FromBody] ApproveExpenseRequest request, CancellationToken cancellationToken)
    {
        var oid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var role = "Expense.Approve";
        try
        {
            await _approvalService.RejectAsync(id, oid, role, request.RejectionReason, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
