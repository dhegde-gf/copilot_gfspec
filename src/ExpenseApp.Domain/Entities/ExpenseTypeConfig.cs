namespace ExpenseApp.Domain.Entities;

/// <summary>Configuration entity for expense types. Seeded from appsettings; maps to D365 expense categories.</summary>
public sealed class ExpenseTypeConfig
{
    /// <summary>Unique short code, e.g. "TRAVEL".</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>Display name shown in the expense type dropdown.</summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Exact category code sent to the D365 OData API.</summary>
    public string D365CategoryCode { get; init; } = string.Empty;

    /// <summary>When false, this type is hidden from the dropdown.</summary>
    public bool IsActive { get; init; } = true;
}
