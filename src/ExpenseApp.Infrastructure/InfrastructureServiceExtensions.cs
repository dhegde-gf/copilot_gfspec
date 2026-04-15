using ExpenseApp.Application.Interfaces;
using ExpenseApp.Infrastructure.BackgroundServices;
using ExpenseApp.Infrastructure.D365;
using ExpenseApp.Infrastructure.Persistence;
using ExpenseApp.Infrastructure.Persistence.Repositories;
using ExpenseApp.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseApp.Infrastructure;

/// <summary>DI registration extension for all Infrastructure layer services.</summary>
public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sql => sql.EnableRetryOnFailure(maxRetryCount: 3)));

        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<IApprovalLogRepository, ApprovalLogRepository>();
        services.AddScoped<IReceiptStorageService, BlobReceiptStorageService>();

        services.AddHttpClient<ID365ExpenseClient, D365ExpenseClient>()
            .AddStandardResilienceHandler();

        services.AddHostedService<D365SyncBackgroundService>();

        return services;
    }
}
