namespace ExpenseApp.Application.DTOs;

/// <summary>Request payload sent to the D365 OData API when creating an expense record.</summary>
public sealed class D365ExpenseRequest
{
    public string EmployeeNumber { get; init; } = string.Empty;
    public string CategoryCode { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string CurrencyCode { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public string? Description { get; init; }
    public Guid IdempotencyKey { get; init; }
}
