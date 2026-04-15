using System.ComponentModel.DataAnnotations;

namespace ExpenseApp.Application.DTOs;

/// <summary>Request payload for creating a new expense submission.</summary>
public sealed class CreateExpenseRequest
{
    [Required]
    [MaxLength(20)]
    public string EmployeeNumber { get; init; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ExpenseType { get; init; } = string.Empty;

    [Required]
    [Range(0.01, 9_999_999.99)]
    public decimal Amount { get; init; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string CurrencyCode { get; init; } = string.Empty;

    [Required]
    public DateOnly Date { get; init; }

    [MaxLength(150)]
    public string? Description { get; init; }

    /// <summary>Client-generated UUID used for idempotent D365 submission. Required; must be unique.</summary>
    [Required]
    public Guid IdempotencyKey { get; init; }
}
