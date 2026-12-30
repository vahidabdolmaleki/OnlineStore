using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace Shop.API.Controllers;

[ApiController]
[Route("api/articles/manage/images")]
public sealed class ArticleUploadsController(IWebHostEnvironment environment) : ControllerBase
{
    private const int MaxBytes = 500 * 1024;

    [HttpPost]
    [RequestSizeLimit(MaxBytes + 65536)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        if (!environment.IsDevelopment() || HttpContext.Connection.RemoteIpAddress is not { } address ||
            !IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address)) return NotFound();
        if (file is null || file.Length < 12 || file.Length > MaxBytes)
            return BadRequest(new { message = "فایل تصویر باید حداکثر ۵۰۰ کیلوبایت باشد." });
        await using var source = file.OpenReadStream();
        var header = new byte[12];
        await source.ReadExactlyAsync(header, ct);
        var extension = header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ? ".png" :
            header[0] == 255 && header[1] == 216 && header[2] == 255 ? ".jpg" :
            header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8) ? ".webp" : null;
        if (extension is null) return BadRequest(new { message = "فقط تصاویر JPEG، PNG یا WebP پذیرفته می‌شوند." });
        var name = Guid.NewGuid().ToString("N") + extension;
        var folder = Path.Combine(environment.WebRootPath, "article-images");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true);
            await output.WriteAsync(header, ct);
            await source.CopyToAsync(output, ct);
        }
        catch
        {
            System.IO.File.Delete(path);
            throw;
        }
        return Ok(new { url = Url.Content($"~/article-images/{name}"), fileName = name });
    }
}
