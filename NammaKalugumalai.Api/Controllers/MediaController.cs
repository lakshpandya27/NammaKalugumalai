using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using MongoDB.Driver.GridFS;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/media")]
public class MediaController : ControllerBase
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<MediaController> _logger;

    public MediaController(IMongoDatabase database, ILogger<MediaController> logger)
    {
        _database = database;
        _logger = logger;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadFile()
    {
        try
        {
            if (!Request.HasFormContentType)
                return BadRequest(new { success = false, message = "Request must be multipart/form-data" });

            var form = await Request.ReadFormAsync();
            var file = form.Files.FirstOrDefault() ?? 
                       form.Files["file"] ?? 
                       form.Files["media"] ?? 
                       form.Files["image"] ?? 
                       form.Files["upload"];

            if (file == null || file.Length == 0)
                return BadRequest(new { success = false, message = "No file uploaded. Please attach a file under key 'file', 'media', or 'image'." });

            var bucket = new GridFSBucket(_database, new GridFSBucketOptions { BucketName = "uploads" });
            
            using var stream = file.OpenReadStream();
            var fileId = await bucket.UploadFromStreamAsync(file.FileName, stream);

            var fileUrl = $"/api/media/{fileId}";

            return Ok(new { success = true, fileId = fileId.ToString(), url = fileUrl, fileName = file.FileName });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload file");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetFile(string id)
    {
        try
        {
            if (!MongoDB.Bson.ObjectId.TryParse(id, out var objectId))
                return BadRequest(new { success = false, message = "Invalid file ID format." });

            var bucket = new GridFSBucket(_database, new GridFSBucketOptions { BucketName = "uploads" });
            var stream = await bucket.OpenDownloadStreamAsync(objectId);
            var fileInfo = await bucket.Find(Builders<GridFSFileInfo>.Filter.Eq("_id", objectId)).FirstOrDefaultAsync();

            if (fileInfo == null)
                return NotFound(new { success = false, message = "File not found." });

            return File(stream, fileInfo.Metadata?.GetValue("contentType", "application/octet-stream").AsString ?? "application/octet-stream", fileInfo.Filename);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve file");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }
}