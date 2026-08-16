using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GridFS;

namespace NammaKalugumalai.Api.Services;

public interface IMediaStorageService
{
    Task<string> UploadMediaAsync(IFormFile file);
    Task<(Stream Stream, string ContentType, string FileName)?> GetMediaAsync(string id);
    Task<bool> DeleteMediaAsync(string id);
}

public class GridFsStorageService : IMediaStorageService
{
    private readonly IGridFSBucket _gridFsBucket;
    private readonly ILogger<GridFsStorageService> _logger;

    public GridFsStorageService(IMongoDatabase database, ILogger<GridFsStorageService> logger)
    {
        _gridFsBucket = new GridFSBucket(database, new GridFSBucketOptions
        {
            BucketName = "media"
        });
        _logger = logger;
    }

    public async Task<string> UploadMediaAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("No file provided.");

        var metadata = new BsonDocument
        {
            { "contentType", file.ContentType ?? "image/jpeg" },
            { "originalFileName", file.FileName },
            { "uploadedAt", DateTime.UtcNow }
        };

        await using var stream = file.OpenReadStream();
        var fileId = await _gridFsBucket.UploadFromStreamAsync(
            file.FileName,
            stream,
            new GridFSUploadOptions { Metadata = metadata }
        );

        _logger.LogInformation($"[MONGODB DB STORAGE] Stored media file inside DB with ID: {fileId}");
        return $"/api/media/{fileId}";
    }

    public async Task<(Stream Stream, string ContentType, string FileName)?> GetMediaAsync(string id)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;

        try
        {
            var stream = await _gridFsBucket.OpenDownloadStreamAsync(objectId);
            var contentType = stream.FileInfo.Metadata != null && stream.FileInfo.Metadata.Contains("contentType")
                ? stream.FileInfo.Metadata["contentType"].AsString
                : "application/octet-stream";

            return (stream, contentType, stream.FileInfo.Filename);
        }
        catch (GridFSFileNotFoundException)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error fetching GridFS media with id: {id}");
            return null;
        }
    }

    public async Task<bool> DeleteMediaAsync(string id)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return false;

        try
        {
            await _gridFsBucket.DeleteAsync(objectId);
            return true;
        }
        catch
        {
            return false;
        }
    }
}