using System.Security.Claims;
using ExpenseApp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseApp.Web.Controllers.Api;

/// <summary>Admin API for managing failed D365 expense sync records.</summary>
[ApiController]
[Route("api/admin/sync")]
[Authorize(Policy = "Expense.Admin")]
public sealed class AdminSyncController : ControllerBase
{
    private readonly AdminSyncService _adminSyncService;

    public AdminSyncController(AdminSyncService adminSyncService)
    {
        _adminSyncService = adminSyncService;
    }

    /// <summary>Returns all expenses with a permanent D365 sync failure.</summary>
    [HttpGet("failed")]
    public async Task<IActionResult> GetFailedAsync(CancellationToken cancellationToken)
    {
        var failed = await _adminSyncService.GetFailedAsync(cancellationToken);
        return Ok(failed);
    }

    /// <summary>Triggers a manual D365 re-sync for the specified expense.</summary>
    /// <response code="204">Re-sync attempt executed (check expense status for result).</response>
    /// <response code="404">Expense not found.</response>
    /// <response code="422">Expense is not in D365SyncFailed state.</response>
    [HttpPost("{id:guid}/retry")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RetrySyncAsync(Guid id, CancellationToken cancellationToken)
    {
        var adminOid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        try
        {
            await _adminSyncService.RetrySyncAsync(id, adminOid, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { detail = ex.Message });
        }
    }
}
