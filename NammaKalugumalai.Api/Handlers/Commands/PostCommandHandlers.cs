using NammaKalugumalai.Api.CQRS;
using NammaKalugumalai.Api.Domain;
using NammaKalugumalai.Api.Repositories;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Handlers.Commands;

public class CreatePostCommandHandler : ICommandHandler<CreatePostCommand, PostDto>
{
    private readonly ISnapshotRepository _snapshotRepo;
    private readonly IEventPublisher _publisher;

    public CreatePostCommandHandler(ISnapshotRepository snapshotRepo, IEventPublisher publisher)
    {
        _snapshotRepo = snapshotRepo;
        _publisher = publisher;
    }

    public async Task<PostDto> HandleAsync(CreatePostCommand command, CancellationToken ct = default)
    {
        var aggregate = PostAggregate.Create(command);
        await _snapshotRepo.SaveSnapshotAsync(aggregate.Snapshot);

        foreach (var @event in aggregate.UncommittedEvents)
        {
            await _publisher.PublishAsync(@event, ct);
        }
        aggregate.ClearEvents();

        return new PostDto
        {
            Id = aggregate.Snapshot.Id,
            Title = aggregate.Snapshot.Title,
            TitleTamil = aggregate.Snapshot.TitleTamil,
            MediaUrl = aggregate.Snapshot.MediaUrl,
            CategoryId = aggregate.Snapshot.CategoryId,
            Caption = aggregate.Snapshot.Caption,
            Items = aggregate.Snapshot.Items,
            CreatedAt = aggregate.Snapshot.CreatedAt
        };
    }
}

public class UpdatePostCommandHandler : ICommandHandler<UpdatePostCommand, bool>
{
    private readonly ISnapshotRepository _snapshotRepo;
    private readonly IEventPublisher _publisher;

    public UpdatePostCommandHandler(ISnapshotRepository snapshotRepo, IEventPublisher publisher)
    {
        _snapshotRepo = snapshotRepo;
        _publisher = publisher;
    }

    public async Task<bool> HandleAsync(UpdatePostCommand command, CancellationToken ct = default)
    {
        var snapshot = await _snapshotRepo.GetByIdAsync(command.Id);
        if (snapshot == null) return false;

        var aggregate = new PostAggregate(snapshot);
        aggregate.Update(command);

        await _snapshotRepo.SaveSnapshotAsync(aggregate.Snapshot);

        foreach (var @event in aggregate.UncommittedEvents)
        {
            await _publisher.PublishAsync(@event, ct);
        }
        aggregate.ClearEvents();

        return true;
    }
}

public class DeletePostCommandHandler : ICommandHandler<DeletePostCommand, bool>
{
    private readonly ISnapshotRepository _snapshotRepo;
    private readonly IEventPublisher _publisher;

    public DeletePostCommandHandler(ISnapshotRepository snapshotRepo, IEventPublisher publisher)
    {
        _snapshotRepo = snapshotRepo;
        _publisher = publisher;
    }

    public async Task<bool> HandleAsync(DeletePostCommand command, CancellationToken ct = default)
    {
        var snapshot = await _snapshotRepo.GetByIdAsync(command.Id);
        if (snapshot == null) return false;

        var aggregate = new PostAggregate(snapshot);
        aggregate.Delete();

        await _snapshotRepo.DeleteSnapshotAsync(command.Id);

        foreach (var @event in aggregate.UncommittedEvents)
        {
            await _publisher.PublishAsync(@event, ct);
        }

        return true;
    }
}
