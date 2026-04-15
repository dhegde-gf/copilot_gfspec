using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using ExpenseApp.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ExpenseApp.Infrastructure.Storage;

internal sealed class BlobReceiptStorageService : IReceiptStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly ILogger<BlobReceiptStorageService> _logger;
    private readonly string _containerName;

    public BlobReceiptStorageService(
        IConfiguration configuration,
        ILogger<BlobReceiptStorageService> logger)
    {
        _logger = logger;
        var connectionString = configuration["BlobStorage:ConnectionString"]
            ?? throw new InvalidOperationException("BlobStorage:ConnectionString configuration is required.");
        _containerName = configuration["BlobStorage:ContainerName"]
            ?? throw new InvalidOperationException("BlobStorage:ContainerName configuration is required.");
        _blobServiceClient = new BlobServiceClient(connectionString);
    }

    public async Task<string> UploadReceiptAsync(Stream fileStream, string contentType, CancellationToken cancellationToken = default)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);

        var blobName = $"receipts/{Guid.NewGuid()}";
        var blobClient = containerClient.GetBlobClient(blobName);

        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        };

        await blobClient.UploadAsync(fileStream, uploadOptions, cancellationToken);
        _logger.LogInformation("Receipt uploaded to blob: {BlobName}", blobName);

        return blobName;
    }
}
