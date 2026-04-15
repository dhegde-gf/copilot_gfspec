using System.Security.Claims;
using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseApp.Web.Controllers.Api;

/// <summary>API controller for expense submission and retrieval.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ExpensesController : ControllerBase
{
    private readonly ExpenseService _expenseService;

    public ExpensesController(ExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    /// <summary>Submit a new expense. Accepts multipart/form-data with an optional receipt file.</summary>
    /// <response code="201">Expense created and synced to D365.</response>
    /// <response code="202">Expense saved; D365 sync pending.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="409">Duplicate idempotency key.</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ExpenseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ExpenseResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostAsync(
        [FromForm] CreateExpenseRequest request,
        IFormFile? receipt,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var userOid = User.FindFirstValue("oid")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

        try
        {
            ReceiptFile? receiptFile = null;
            if (receipt is not null && receipt.Length > 0)
                receiptFile = new ReceiptFile(receipt.OpenReadStream(), receipt.ContentType, receipt.Length);

            var (expense, d365Synced) = await _expenseService.CreateAsync(request, receiptFile, userOid, cancellationToken);
            return d365Synced
                ? CreatedAtAction(nameof(GetByIdAsync), new { id = expense.Id }, expense)
                : Accepted(expense);
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError("receipt", ex.Message);
            return ValidationProblem(ModelState);
        }
        catch (InvalidOperationException)
        {
            return Conflict(new { detail = "An expense with this idempotency key already exists." });
        }
    }

    /// <summary>Get a specific expense by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ExpenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var userOid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var all = await _expenseService.GetByUserAsync(userOid, cancellationToken: cancellationToken);
        var expense = all.FirstOrDefault(e => e.Id == id);
        return expense is not null ? Ok(expense) : NotFound();
    }

    /// <summary>Get the current user's expenses, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ExpenseResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userOid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var expenses = await _expenseService.GetByUserAsync(userOid, page, pageSize, cancellationToken);
        return Ok(expenses);
    }
}
