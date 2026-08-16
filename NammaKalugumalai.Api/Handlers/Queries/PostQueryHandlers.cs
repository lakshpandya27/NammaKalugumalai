using MongoDB.Driver;
using NammaKalugumalai.Api.CQRS;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Handlers.Queries;

public class GetAllPostsQueryHandler : IQueryHandler<GetAllPostsQuery, List<PostDto>>
{
    private readonly IMongoCollection<PostDto> _readCollection;

    public GetAllPostsQueryHandler(IConfiguration config)
    {
        var settings = config.GetSection("MongoDbSettings").Get<MongoDbSettings>();
        var client = new MongoClient(settings?.ConnectionString ?? "mongodb://localhost:27017");
        var database = client.GetDatabase(settings?.DatabaseName ?? "NammaKalugumalaiDb");
        _readCollection = database.GetCollection<PostDto>("Posts");
    }

    public async Task<List<PostDto>> HandleAsync(GetAllPostsQuery query, CancellationToken ct = default)
    {
        return await _readCollection.Find(_ => true).ToListAsync(ct);
    }
}

public class GetPostByIdQueryHandler : IQueryHandler<GetPostByIdQuery, PostDto?>
{
    private readonly IMongoCollection<PostDto> _readCollection;

    public GetPostByIdQueryHandler(IConfiguration config)
    {
        var settings = config.GetSection("MongoDbSettings").Get<MongoDbSettings>();
        var client = new MongoClient(settings?.ConnectionString ?? "mongodb://localhost:27017");
        var database = client.GetDatabase(settings?.DatabaseName ?? "NammaKalugumalaiDb");
        _readCollection = database.GetCollection<PostDto>("Posts");
    }

    public async Task<PostDto?> HandleAsync(GetPostByIdQuery query, CancellationToken ct = default)
    {
        return await _readCollection.Find(x => x.Id == query.Id).FirstOrDefaultAsync(ct);
    }
}
