using MongoDB.Bson.Serialization.Attributes;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Domain;

// Write Store Snapshot
public class PostSnapshot
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TitleTamil { get; set; } = string.Empty;
    public string MediaUrl { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public List<TaggedItemDto> Items { get; set; } = new();
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// Aggregate Root logic
public class PostAggregate
{
    public PostSnapshot Snapshot { get; private set; }
    private readonly List<object> _uncommittedEvents = new();

    public IReadOnlyList<object> UncommittedEvents => _uncommittedEvents.AsReadOnly();

    public PostAggregate(PostSnapshot snapshot)
    {
        Snapshot = snapshot;
    }

    public static PostAggregate Create(CreatePostCommand command)
    {
        var id = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;

        var snapshot = new PostSnapshot
        {
            Id = id,
            Title = command.Title,
            TitleTamil = command.TitleTamil,
            MediaUrl = command.MediaUrl,
            CategoryId = command.CategoryId,
            Caption = command.Caption,
            Items = command.Items ?? new(),
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        };

        var aggregate = new PostAggregate(snapshot);
        aggregate._uncommittedEvents.Add(new PostCreatedEvent(
            id, command.Title, command.TitleTamil, command.MediaUrl,
            command.CategoryId, command.Caption, snapshot.Items, now
        ));

        return aggregate;
    }

    public void Update(UpdatePostCommand command)
    {
        Snapshot.Title = command.Title;
        Snapshot.TitleTamil = command.TitleTamil;
        Snapshot.MediaUrl = command.MediaUrl;
        Snapshot.CategoryId = command.CategoryId;
        Snapshot.Caption = command.Caption;
        Snapshot.Items = command.Items ?? new();
        Snapshot.Version++;
        Snapshot.UpdatedAt = DateTime.UtcNow;

        _uncommittedEvents.Add(new PostUpdatedEvent(
            Snapshot.Id, command.Title, command.TitleTamil, command.MediaUrl,
            command.CategoryId, command.Caption, Snapshot.Items, Snapshot.UpdatedAt
        ));
    }

    public void Delete()
    {
        _uncommittedEvents.Add(new PostDeletedEvent(Snapshot.Id));
    }

    public void ClearEvents() => _uncommittedEvents.Clear();
}
