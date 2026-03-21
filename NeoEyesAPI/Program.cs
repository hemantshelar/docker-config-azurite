using System.ComponentModel;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin());
});

var app = builder.Build();

app.UseCors();

var connectionString = Environment.GetEnvironmentVariable("AZURITE_CONNECTION")
    ?? "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://azurite:10000/devstoreaccount1;";
var containerName = Environment.GetEnvironmentVariable("BLOB_CONTAINER") ?? "neoeyes";

BlobContainerClient? containerClient = null;

app.MapGet("/", () => Results.Json(new { status = "ok", service = "neoeyes-api" }));
app.MapGet("/health", () => Results.Json(new { status = "ok", service = "neoeyes-api" }));

app.MapPost("/upload", async (
    HttpContext context,
    [FromHeader(Name = "X-Device-ID")]
    [Description("Device identifier for blob path (e.g. NE301 device ID). Optional; falls back to X-NeoEyes-ID or 'unknown'.")]
    string? xDeviceId) =>
{
    var deviceId = xDeviceId
        ?? context.Request.Headers["X-NeoEyes-ID"].FirstOrDefault()
        ?? "unknown";

    var contentType = context.Request.ContentType ?? "";

    byte[] data;
    string blobName;
    string blobContentType = "image/jpeg";
    string ext = ".jpg";

    if (contentType.Contains("application/json"))
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync();
        var json = JsonDocument.Parse(body);

        if (json.RootElement.TryGetProperty("image", out var imageProp))
        {
            var base64 = imageProp.GetString() ?? "";
            data = Convert.FromBase64String(base64);
        }
        else
        {
            data = System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }));
            blobContentType = "application/json";
            ext = ".json";
        }
        blobName = GetBlobName(deviceId, ext);
    }
    else if (contentType.Contains("multipart/form-data"))
    {
        var form = await context.Request.ReadFormAsync();
        var file = form.Files["image"] ?? form.Files["file"] ?? form.Files["photo"] ?? form.Files.FirstOrDefault();

        if (file is null)
            return Results.Json(new { error = "No image in multipart" }, statusCode: 400);

        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        data = ms.ToArray();
        blobContentType = file.ContentType ?? "image/jpeg";
        ext = string.IsNullOrEmpty(Path.GetExtension(file.FileName)) ? ".jpg" : Path.GetExtension(file.FileName);
        blobName = GetBlobName(deviceId, ext);
    }
    else if (contentType.StartsWith("image/"))
    {
        using var ms = new MemoryStream();
        await context.Request.Body.CopyToAsync(ms);
        data = ms.ToArray();
        blobContentType = contentType.Split(';')[0].Trim();
        ext = blobContentType switch
        {
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => ".jpg"
        };
        blobName = GetBlobName(deviceId, ext);
    }
    else
    {
        using var ms = new MemoryStream();
        await context.Request.Body.CopyToAsync(ms);
        data = ms.ToArray();
        if (data.Length < 100)
            return Results.Json(new { error = "Unsupported Content-Type. Use JSON with base64 image, multipart/form-data, or raw image." }, statusCode: 400);
        blobName = GetBlobName(deviceId, ".jpg");
    }

    try
    {
        containerClient ??= await EnsureContainerAsync(connectionString, containerName);
        var blobClient = containerClient.GetBlobClient(blobName);
        await using var uploadStream = new MemoryStream(data);
        await blobClient.UploadAsync(uploadStream, new Azure.Storage.Blobs.Models.BlobHttpHeaders { ContentType = blobContentType });

        Console.WriteLine($"[Upload] {blobName}");
        return Results.Json(new { ok = true, blob = blobName });
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[Upload error] {ex.Message}");
        return Results.Json(new { error = ex.Message }, statusCode: 500);
    }
})
.WithSummary("Upload image")
.WithDescription("Upload image from NE301 or other clients. Accepts JSON (base64 image), multipart/form-data, or raw image. Use X-Device-ID header to identify the device in blob paths.");

app.MapGet("/test/health", () => Results.Json(new { status = "ok", result = "Service up and running" }));

app.MapOpenApi();
app.MapScalarApiReference(options => options.WithTitle("NeoEyes API"));

string GetBlobName(string deviceId, string ext)
{
    var now = DateTime.UtcNow;
    var dateStr = now.ToString("yyyy-MM-dd");
    var timeStr = now.ToString("yyyy-MM-ddTHH-mm-ss");
    return $"{deviceId}/{dateStr}/{timeStr}{ext}";
}

async Task<BlobContainerClient> EnsureContainerAsync(string conn, string name)
{
    for (var i = 0; i < 10; i++)
    {
        try
        {
            var client = new BlobServiceClient(conn);
            var container = client.GetBlobContainerClient(name);
            await container.CreateIfNotExistsAsync();
            Console.WriteLine("[Server] NeoEyes NE301 → Azurite (HTTP)");
            return container;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Azurite] Waiting... ({ex.Message})");
            await Task.Delay(3000);
        }
    }
    throw new InvalidOperationException("Failed to connect to Azurite. Is Azurite running?");
}

app.Run();
