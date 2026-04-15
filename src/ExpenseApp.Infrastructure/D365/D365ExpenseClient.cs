using System.Net.Http.Json;
using System.Text.Json;
using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ExpenseApp.Infrastructure.D365;

internal sealed class D365ExpenseClient : ID365ExpenseClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<D365ExpenseClient> _logger;
    private readonly string _baseUrl;

    public D365ExpenseClient(HttpClient httpClient, IConfiguration configuration, ILogger<D365ExpenseClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _baseUrl = configuration["D365:BaseUrl"]
            ?? throw new InvalidOperationException("D365:BaseUrl configuration is required.");
    }

    public async Task<string> CreateExpenseAsync(D365ExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            EmployeeNumber = request.EmployeeNumber,
            CategoryCode = request.CategoryCode,
            Amount = request.Amount,
            CurrencyCode = request.CurrencyCode,
            Date = request.Date.ToString("yyyy-MM-dd"),
            Description = request.Description,
            IdempotencyKey = request.IdempotencyKey.ToString()
        };

        var url = $"{_baseUrl.TrimEnd('/')}/expenses";
        var response = await _httpClient.PostAsJsonAsync(url, payload, cancellationToken);

        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);

        if (doc.RootElement.TryGetProperty("recordId", out var recordIdElement))
            return recordIdElement.GetString() ?? throw new InvalidOperationException("D365 returned a null recordId.");

        throw new InvalidOperationException("D365 response did not contain a 'recordId' field.");
    }
}
