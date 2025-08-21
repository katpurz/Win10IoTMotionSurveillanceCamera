using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AzureWebsite.Net9.Controllers;

public class HomeController(BlobServiceClient blobServiceClient, IOptions<StorageOptions> options, ILogger<HomeController> logger) : Controller
{
    private readonly BlobServiceClient _blobServiceClient = blobServiceClient;
    private readonly StorageOptions _storage = options.Value;
    private readonly ILogger<HomeController> _logger = logger;

    public async Task<IActionResult> Index(bool all = false)
    {
        var container = _blobServiceClient.GetBlobContainerClient(_storage.Container);
        var items = new List<BlobViewModel>();

        await foreach (BlobItem blob in container.GetBlobsAsync())
        {
            items.Add(new BlobViewModel
            {
                Name = blob.Name,
                LastModified = blob.Properties.LastModified?.UtcDateTime,
                SizeBytes = blob.Properties.ContentLength ?? 0,
                Url = GetBlobReadUri(container, blob.Name, TimeSpan.FromHours(1))
            });
        }

        items = (all ? items : items.OrderByDescending(i => i.LastModified).Take(12)).ToList();

        ViewBag.All = all;
        return View(items.OrderByDescending(i => i.LastModified));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return RedirectToAction(nameof(Index));

        var container = _blobServiceClient.GetBlobContainerClient(_storage.Container);
        var blob = container.GetBlobClient(name);
        var deletedResponse = await blob.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots);
        var deleted = deletedResponse.Value;

        TempData["Message"] = deleted ? $"Deleted '{name}'." : $"Blob '{name}' not found.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSelected([FromForm] List<string> names)
    {
        if (names is null || names.Count == 0)
        {
            TempData["Message"] = "No pictures selected.";
            return RedirectToAction(nameof(Index));
        }

        var container = _blobServiceClient.GetBlobContainerClient(_storage.Container);
        int deletedCount = 0;

        foreach (var n in names.Distinct())
        {
            try
            {
                var blob = container.GetBlobClient(n);
                var res = await blob.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots);
                if (res.Value) deletedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete blob {Name}", n);
            }
        }

        TempData["Message"] = $"Deleted {deletedCount} of {names.Count} selected.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAll()
    {
        var container = _blobServiceClient.GetBlobContainerClient(_storage.Container);
        int total = 0, deleted = 0;

        await foreach (var b in container.GetBlobsAsync())
        {
            total++;
            try
            {
                var blob = container.GetBlobClient(b.Name);
                var res = await blob.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots);
                if (res.Value) deleted++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete blob {Name}", b.Name);
            }
        }

        TempData["Message"] = $"Deleted {deleted} of {total} pictures.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult About()
    {
        ViewBag.Message = "Client app to display piMotCam photos.";
        return View();
    }

    public IActionResult Contact()
    {
        ViewBag.Message = "piMotCam v1.0";
        return View();
    }

    private static Uri GetBlobReadUri(BlobContainerClient container, string blobName, TimeSpan lifetime)
    {
        var blobClient = container.GetBlobClient(blobName);

        if (blobClient.CanGenerateSasUri)
        {
            var sas = new BlobSasBuilder
            {
                BlobContainerName = container.Name,
                BlobName = blobName,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.Add(lifetime)
            };
            sas.SetPermissions(BlobSasPermissions.Read);
            return blobClient.GenerateSasUri(sas);
        }

        // Container may be public; fall back to direct URL
        return blobClient.Uri;
    }
}

public sealed class BlobViewModel
{
    public string Name { get; set; } = string.Empty;
    public Uri Url { get; set; } = default!;
    public DateTime? LastModified { get; set; }
    public long SizeBytes { get; set; }
}
