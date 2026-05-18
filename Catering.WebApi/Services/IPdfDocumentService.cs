namespace Catering.WebApi.Services;

public interface IPdfDocumentService
{
    /// <summary>
    /// Generates receipt and agreement PDFs, updates the order, and logs outcome.
    /// Does not throw on failure (post-checkout background use).
    /// </summary>
    Task GenerateAndPersistOrderDocumentsAsync(int orderId, CancellationToken ct);

    /// <summary>
    /// Regenerates both PDFs for an existing order. Throws if the order is missing or generation fails.
    /// </summary>
    Task RegenerateOrderDocumentsAsync(int orderId, CancellationToken ct);
}
