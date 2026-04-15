namespace ExpenseApp.Application.Services;

/// <summary>File upload metadata passed from the Web layer to the Application layer.</summary>
public sealed record ReceiptFile(Stream Content, string ContentType, long SizeBytes);

/// <summary>Validates uploaded receipt files for type, size, and receipt threshold rules.</summary>
public sealed class ReceiptValidator
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "application/pdf"
    };

    /// <summary>Validates the receipt file. Returns null on success or an error message on failure.</summary>
    public string? Validate(ReceiptFile? file, decimal amount, decimal threshold)
    {
        if (file is null)
        {
            return amount > threshold
                ? $"A receipt is required when the expense amount exceeds {threshold:C}."
                : null;
        }

        if (!AllowedContentTypes.Contains(file.ContentType))
            return "Receipt must be a JPEG, PNG, or PDF file.";

        if (file.SizeBytes == 0)
            return "Receipt file must not be empty.";

        if (file.SizeBytes > MaxFileSizeBytes)
            return "Receipt file must not exceed 5 MB.";

        return null;
    }
}
