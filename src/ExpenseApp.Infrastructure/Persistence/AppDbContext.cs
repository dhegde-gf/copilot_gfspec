using ExpenseApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ExpenseApp.Infrastructure.Persistence;

/// <summary>EF Core database context for the ExpenseApp. Seed data is loaded from IConfiguration.</summary>
public sealed class AppDbContext : DbContext
{
    private readonly IConfiguration? _configuration;

    public AppDbContext(DbContextOptions<AppDbContext> options, IConfiguration? configuration = null)
        : base(options)
    {
        _configuration = configuration;
    }

    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ApprovalLog> ApprovalLogs => Set<ApprovalLog>();
    public DbSet<ExpenseTypeConfig> ExpenseTypeConfigs => Set<ExpenseTypeConfig>();
    public DbSet<CurrencyConfig> CurrencyConfigs => Set<CurrencyConfig>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        SeedLookupData(modelBuilder);
    }

    private void SeedLookupData(ModelBuilder modelBuilder)
    {
        if (_configuration is null) return;

        var expenseTypes = _configuration
            .GetSection("ExpenseTypes")
            .Get<List<ExpenseTypeConfig>>() ?? [];

        var currencies = _configuration
            .GetSection("Currencies")
            .Get<List<CurrencyConfig>>() ?? [];

        if (expenseTypes.Count > 0)
            modelBuilder.Entity<ExpenseTypeConfig>().HasData(expenseTypes);

        if (currencies.Count > 0)
            modelBuilder.Entity<CurrencyConfig>().HasData(currencies);
    }
}
