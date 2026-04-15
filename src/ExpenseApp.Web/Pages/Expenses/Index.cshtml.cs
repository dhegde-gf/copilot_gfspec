using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace ExpenseApp.Web.Pages.Expenses;

[Authorize]
public sealed class IndexModel : PageModel
{
    private readonly ExpenseService _expenseService;
    private readonly IConfiguration _configuration;

    public IndexModel(ExpenseService expenseService, IConfiguration configuration)
    {
        _expenseService = expenseService;
        _configuration = configuration;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public List<SelectListItem> ExpenseTypeOptions { get; private set; } = new();
    public List<SelectListItem> CurrencyOptions { get; private set; } = new();
    public string? SuccessMessage { get; private set; }
    public string? ErrorMessage { get; private set; }
    public decimal ReceiptThreshold { get; private set; }

    public void OnGet()
    {
        Input.EmployeeNumber = User.FindFirstValue("preferred_username")?.Split('@')[0] ?? string.Empty;
        Input.IdempotencyKey = Guid.NewGuid();
        ReceiptThreshold = _configuration.GetValue<decimal>("ReceiptThreshold", 25.00m);
        PopulateDropdowns();
    }

    public async Task<IActionResult> OnPostAsync(IFormFile? receipt, CancellationToken cancellationToken)
    {
        ReceiptThreshold = _configuration.GetValue<decimal>("ReceiptThreshold", 25.00m);
        PopulateDropdowns();

        if (!ModelState.IsValid)
            return Page();

        var userOid = User.FindFirstValue("oid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        try
        {
            var request = new CreateExpenseRequest
            {
                EmployeeNumber = Input.EmployeeNumber,
                ExpenseType = Input.ExpenseType,
                Amount = Input.Amount,
                CurrencyCode = Input.CurrencyCode,
                Date = Input.Date,
                Description = Input.Description,
                IdempotencyKey = Input.IdempotencyKey
            };

            ReceiptFile? receiptFile = null;
            if (receipt is not null && receipt.Length > 0)
                receiptFile = new ReceiptFile(receipt.OpenReadStream(), receipt.ContentType, receipt.Length);

            var (_, d365Synced) = await _expenseService.CreateAsync(request, receiptFile, userOid, cancellationToken);

            SuccessMessage = d365Synced
                ? "Expense submitted and synced to D365 Finance."
                : "Expense submitted. D365 sync is pending and will complete automatically.";

            ModelState.Clear();
            Input = new InputModel
            {
                EmployeeNumber = User.FindFirstValue("preferred_username")?.Split('@')[0] ?? string.Empty,
                IdempotencyKey = Guid.NewGuid()
            };
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError("receipt", ex.Message);
        }
        catch (InvalidOperationException)
        {
            ErrorMessage = "A duplicate expense was detected. Please refresh and try again.";
        }

        return Page();
    }

    private void PopulateDropdowns()
    {
        var types = _configuration.GetSection("ExpenseTypes").Get<List<ExpenseTypeOption>>() ?? new();
        ExpenseTypeOptions = types
            .Where(t => t.IsActive)
            .Select(t => new SelectListItem(t.DisplayName, t.Code))
            .ToList();

        var currencies = _configuration.GetSection("Currencies").Get<List<CurrencyOption>>() ?? new();
        CurrencyOptions = currencies
            .Where(c => c.IsActive)
            .Select(c => new SelectListItem(c.DisplayName, c.Code))
            .ToList();
    }

    public sealed class InputModel
    {
        public string EmployeeNumber { get; set; } = string.Empty;
        public string ExpenseType { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;
        public DateOnly Date { get; set; }
        public string? Description { get; set; }
        public Guid IdempotencyKey { get; set; }
    }

    private sealed class ExpenseTypeOption
    {
        public string Code { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public bool IsActive { get; init; } = true;
    }

    private sealed class CurrencyOption
    {
        public string Code { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public bool IsActive { get; init; } = true;
    }
}
