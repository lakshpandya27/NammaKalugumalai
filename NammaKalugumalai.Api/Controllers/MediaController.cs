using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GridFS;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/media")]
public class MediaController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly IGridFSBucket _gridFsBucket;

    public MediaController(IWebHostEnvironment env, IMongoDatabase db)
    {
        _env = env;
        _gridFsBucket = new GridFSBucket(db, new GridFSBucketOptions { BucketName = "media" });
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadMedia([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file uploaded." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".mp4", ".mov" };
        if (!allowedExts.Contains(ext))
            return BadRequest(new { success = false, message = "Unsupported file type." });

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var uploadsPath = Path.Combine(webRoot, "uploads");
        if (!Directory.Exists(uploadsPath))
            Directory.CreateDirectory(uploadsPath);

        var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadsPath, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var isVideo = ext == ".mp4" || ext == ".mov";
        return Ok(new
        {
            success = true,
            url = $"/uploads/{uniqueFileName}",
            mediaType = isVideo ? "video" : "image",
            fileName = uniqueFileName
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetMedia(string id)
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var directFile = Path.Combine(webRoot, "uploads", id);
        if (System.IO.File.Exists(directFile))
        {
            var ext = Path.GetExtension(directFile).ToLowerInvariant();
            var contentType = ext switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".mp4" => "video/mp4",
                ".mov" => "video/quicktime",
                _ => "image/jpeg"
            };
            return PhysicalFile(directFile, contentType);
        }

        if (ObjectId.TryParse(id, out var objectId))
        {
            try
            {
                var stream = await _gridFsBucket.OpenDownloadStreamAsync(objectId);
                var contentType = stream.FileInfo.Metadata != null && stream.FileInfo.Metadata.Contains("contentType")
                    ? stream.FileInfo.Metadata["contentType"].AsString
                    : "image/jpeg";
                return File(stream, contentType);
            }
            catch (GridFSFileNotFoundException) { }
            catch (Exception) { }
        }

        return NotFound();
    }
}