using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace NeoEyesFunctions;

/// <summary>
/// Blob-triggered function. Fires when an image is uploaded to the neoeyes container.
/// Naming: ProcessEventImage follows Microsoft verb-noun convention (e.g. ProcessBlob, HandleImage).
/// </summary>
public class ProcessEventImage
{
    private readonly ILogger<ProcessEventImage> _logger;

    public ProcessEventImage(ILogger<ProcessEventImage> logger)
    {
        _logger = logger;
    }

    [Function("ProcessEventImage")]
    public void Run(
        [BlobTrigger("neoeyes/{name}", Connection = "AzureWebJobsStorage")] byte[] blobContent,
        string name)
    {
        _logger.LogInformation("Event image detected: {Name} ({Size} bytes)", name, blobContent?.Length ?? 0);

        // TODO: Add your processing logic (e.g. AI inference, metadata extraction, notifications)
    }
}
