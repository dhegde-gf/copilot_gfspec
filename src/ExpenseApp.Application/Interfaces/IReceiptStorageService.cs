namespace ExpenseApp.Application.Interfaces;

/// <summary>Facade for Azure Blob Storage receipt upload operations.</summary>
public interface IReceiptStorageService
{
    /// <summary>
    /// Uploads a receipt stream to Azure Blob Storage.
    /// </summary>
    /// <param name="fileStream">The receipt file content.</param>
    /// <param name="contentType">MIME type of the file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The blob storage key (relative path) that uniquely identifies the uploaded receipt.</returns>
    Task<string> UploadReceiptAsync(Stream fileStream, string contentType, CancellationToken cancellationToken = default);
}
