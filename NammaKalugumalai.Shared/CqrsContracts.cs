namespace NammaKalugumalai.Shared;

// --- Commands ---
public record CreatePostCommand(
    string Title,
    string TitleTamil,
    string MediaUrl,
    string CategoryId,
    string Caption,
    List<TaggedItemDto> Items
);

public record UpdatePostCommand(
    string Id,
    string Title,
    string TitleTamil,
    string MediaUrl,
    string CategoryId,
    string Caption,
    List<TaggedItemDto> Items
);

public record DeletePostCommand(string Id);

// --- Queries ---
public record GetAllPostsQuery();
public record GetPostByIdQuery(string Id);

// --- Domain Events ---
public record PostCreatedEvent(
    string Id,
    string Title,
    string TitleTamil,
    string MediaUrl,
    string CategoryId,
    string Caption,
    List<TaggedItemDto> Items,
    DateTime CreatedAt
);

public record PostUpdatedEvent(
    string Id,
    string Title,
    string TitleTamil,
    string MediaUrl,
    string CategoryId,
    string Caption,
    List<TaggedItemDto> Items,
    DateTime UpdatedAt
);

public record PostDeletedEvent(string Id);
