using ExpenseApp.Application.DTOs;

namespace ExpenseApp.Application.Interfaces;

/// <summary>Facade for Dynamics 365 expense creation calls.</summary>
public interface ID365ExpenseClient
{
    /// <summary>Creates an expense record in D365 and returns the D365 record ID on success.</summary>
    Task<string> CreateExpenseAsync(D365ExpenseRequest request, CancellationToken cancellationToken = default);
}
