using MongoDB.Driver;
using NammaKalugumalai.Api.CQRS;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Handlers.Events;

public class PostViewModelGenerator : 
    IEventHandler<PostCreatedEvent>,
    IEventHandler<PostUpdatedEvent>,
    IEventHandler<PostDeletedEvent>
{
    private readonly IMongoCollection<PostDto> _readCollection;

    public PostViewModelGenerator(IConfiguration config)
    {
        var settings = config.GetSection("MongoDbSettings").Get<MongoDbSettings>();
        var client = new MongoClient(settings?.ConnectionString ?? "mongodb://localhost:27017");
        var database = client.GetDatabase(settings?.DatabaseName ?? "NammaKalugumalaiDb");
        _readCollection = database.GetCollection<PostDto>("Posts"); // Projected Read Store
    }

    public async Task HandleAsync(PostCreatedEvent @event, CancellationToken ct = default)
    {
        var postDto = new PostDto
        {
            Id = @event.Id,
            Title = @event.Title,
            TitleTamil = @event.TitleTamil,
            MediaUrl = @event.MediaUrl,
            CategoryId = @event.CategoryId,
            Caption = @event.Caption,
            Items = @event.Items,
            CreatedAt = @event.CreatedAt
        };

        await _readCollection.InsertOneAsync(postDto, cancellationToken: ct);
    }

    public async Task HandleAsync(PostUpdatedEvent @event, CancellationToken ct = default)
    {
        var update = Builders<PostDto>.Update
            .Set(x => x.Title, @event.Title)
            .Set(x => x.TitleTamil, @event.TitleTamil)
            .Set(x => x.MediaUrl, @event.MediaUrl)
            .Set(x => x.CategoryId, @event.CategoryId)
            .Set(x => x.Caption, @event.Caption)
            .Set(x => x.Items, @event.Items);

        await _readCollection.UpdateOneAsync(x => x.Id == @event.Id, update, cancellationToken: ct);
    }

    public async Task HandleAsync(PostDeletedEvent @event, CancellationToken ct = default)
    {
        await _readCollection.DeleteOneAsync(x => x.Id == @event.Id, cancellationToken: ct);
    }
}
