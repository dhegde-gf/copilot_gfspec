using ExpenseApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpenseApp.Web.Controllers.Api;

/// <summary>API controller that exposes active expense types and currencies for dropdown population.</summary>
[ApiController]
[Route("api/config")]
public sealed class ConfigController : ControllerBase
{
    private readonly AppDbContext _context;

    public ConfigController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Returns all active expense types.</summary>
    [HttpGet("expense-types")]
    public async Task<IActionResult> GetExpenseTypesAsync(CancellationToken cancellationToken)
    {
        var types = await _context.ExpenseTypeConfigs
            .Where(t => t.IsActive)
            .Select(t => new { t.Code, t.DisplayName })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(types);
    }

    /// <summary>Returns all active currencies.</summary>
    [HttpGet("currencies")]
    public async Task<IActionResult> GetCurrenciesAsync(CancellationToken cancellationToken)
    {
        var currencies = await _context.CurrencyConfigs
            .Where(c => c.IsActive)
            .Select(c => new { c.Code, c.DisplayName })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(currencies);
    }
}
