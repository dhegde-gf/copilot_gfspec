namespace ExpenseApp.Domain.Entities;

/// <summary>Configuration entity for supported ISO 4217 currency codes. Seeded from appsettings.</summary>
public sealed class CurrencyConfig
{
    /// <summary>ISO 4217 currency code, e.g. "USD".</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>Display name shown in the currency dropdown, e.g. "US Dollar".</summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>When false, this currency is hidden from the dropdown.</summary>
    public bool IsActive { get; init; } = true;
}
