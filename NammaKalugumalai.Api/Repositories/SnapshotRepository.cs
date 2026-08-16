using MongoDB.Driver;
using NammaKalugumalai.Api.Domain;

namespace NammaKalugumalai.Api.Repositories;

public interface ISnapshotRepository
{
    Task<PostSnapshot?> GetByIdAsync(string id);
    Task SaveSnapshotAsync(PostSnapshot snapshot);
    Task DeleteSnapshotAsync(string id);
}

public class SnapshotRepository : ISnapshotRepository
{
    private readonly IMongoCollection<PostSnapshot> _collection;

    public SnapshotRepository(IConfiguration config)
    {
        var settings = config.GetSection("MongoDbSettings").Get<MongoDbSettings>();
        var client = new MongoClient(settings?.ConnectionString ?? "mongodb://localhost:27017");
        var database = client.GetDatabase(settings?.DatabaseName ?? "NammaKalugumalaiDb");
        _collection = database.GetCollection<PostSnapshot>("PostSnapshots");
    }

    public async Task<PostSnapshot?> GetByIdAsync(string id)
    {
        return await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();
    }

    public async Task SaveSnapshotAsync(PostSnapshot snapshot)
    {
        await _collection.ReplaceOneAsync(
            x => x.Id == snapshot.Id,
            snapshot,
            new ReplaceOptions { IsUpsert = true }
        );
    }

    public async Task DeleteSnapshotAsync(string id)
    {
        await _collection.DeleteOneAsync(x => x.Id == id);
    }
}
