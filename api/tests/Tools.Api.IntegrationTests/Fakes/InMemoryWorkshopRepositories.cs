using Tools.Api.Modules.Dofus.Breeds.Domain;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Ateliers, tags et liens en mémoire, sans objets, classes ni métiers ; le lecteur rend les ateliers sans liens.
public sealed class InMemoryWorkshopRepositories : IWorkshopRepository, IWorkshopTagRepository, IWorkshopReader
{
    private sealed record StoredWorkshop(long Id, long UserId, int GameVersionId, Workshop Workshop, HashSet<long> TagIds);
    private sealed record StoredTag(long Id, long UserId, int GameVersionId, WorkshopTag Tag);

    private readonly List<StoredWorkshop> workshops = [];
    private readonly List<StoredTag> tags = [];
    private readonly List<(long WorkshopId, WorkshopLink Link)> links = [];
    private long nextId = 1;

    // Workshops
    public Task<Workshop?> FindOwned(long userId, long workshopId) =>
        Task.FromResult(workshops.FirstOrDefault(w => w.Id == workshopId && w.UserId == userId)?.Workshop);

    Task<bool> IWorkshopRepository.ExistsWithName(long userId, int gameVersionId, string? name) =>
        Task.FromResult(workshops.Any(w => w.UserId == userId && w.GameVersionId == gameVersionId && w.Workshop.Name == name));

    Task<bool> IWorkshopRepository.ExistsOtherWithName(long userId, long workshopId, string? name)
    {
        var current = workshops.FirstOrDefault(w => w.Id == workshopId && w.UserId == userId);
        return Task.FromResult(current is not null && workshops.Any(w =>
            w.UserId == userId && w.GameVersionId == current.GameVersionId && w.Workshop.Name == name && w.Id != workshopId));
    }

    public Task<long> Create(long userId, int gameVersionId, Workshop workshop)
    {
        var id = nextId++;
        workshops.Add(new StoredWorkshop(id, userId, gameVersionId, Workshop.Rehydrate(id, workshop.Name, workshop.Active, workshop.Pinned), []));
        return Task.FromResult(id);
    }

    public Task Update(long userId, Workshop workshop)
    {
        var index = workshops.FindIndex(w => w.Id == workshop.Id && w.UserId == userId);
        workshops[index] = workshops[index] with { Workshop = workshop };
        return Task.CompletedTask;
    }

    Task IWorkshopRepository.Delete(long userId, long workshopId)
    {
        workshops.RemoveAll(w => w.Id == workshopId && w.UserId == userId);
        return Task.CompletedTask;
    }

    public Task AddTags(long userId, long workshopId, IReadOnlyCollection<long> tagIds)
    {
        var workshop = workshops.Single(w => w.Id == workshopId && w.UserId == userId);
        foreach (var tagId in tagIds.Where(tagId => tags.Any(t => t.Id == tagId && t.UserId == userId))) workshop.TagIds.Add(tagId);
        return Task.CompletedTask;
    }

    public Task RemoveTag(long userId, long workshopId, long tagId)
    {
        workshops.Single(w => w.Id == workshopId && w.UserId == userId).TagIds.Remove(tagId);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsInVersion(long workshopId, int gameVersionId) =>
        Task.FromResult(workshops.Any(w => w.Id == workshopId && w.GameVersionId == gameVersionId));

    public Task<List<WorkshopItemQuantity>> FindItemQuantities(long workshopId) => Task.FromResult(new List<WorkshopItemQuantity>());

    public Task<int> CountLinks(long workshopId) => Task.FromResult(links.Count(l => l.WorkshopId == workshopId));

    public Task<WorkshopLink?> FindLink(long workshopId, long linkId) =>
        Task.FromResult(links.Where(l => l.WorkshopId == workshopId && l.Link.Id == linkId).Select(l => l.Link).FirstOrDefault());

    public Task<long> AddLink(long workshopId, WorkshopLinkSource source, string url, string label)
    {
        var id = nextId++;
        links.Add((workshopId, new WorkshopLink(id, source, url, label)));
        return Task.FromResult(id);
    }

    public Task UpdateLink(long workshopId, long linkId, string url, string label)
    {
        var index = links.FindIndex(l => l.WorkshopId == workshopId && l.Link.Id == linkId);
        links[index] = (workshopId, links[index].Link with { Url = url, Label = label });
        return Task.CompletedTask;
    }

    public Task<int> DeleteLink(long workshopId, long linkId) =>
        Task.FromResult(links.RemoveAll(l => l.WorkshopId == workshopId && l.Link.Id == linkId));

    public Task<Dictionary<long, long>> FindBreedAssetIds(int gameVersionId, IReadOnlyCollection<long> breedIds) =>
        Task.FromResult(new Dictionary<long, long>());

    public Task AddBreeds(long workshopId, int gameVersionId, IReadOnlyDictionary<long, BreedSex> sexByBreedId) => Task.CompletedTask;

    public Task RemoveBreed(long workshopId, long breedId) => Task.CompletedTask;

    public Task AddJobs(long workshopId, int gameVersionId, IReadOnlyCollection<long> jobIds) => Task.CompletedTask;

    public Task RemoveJob(long workshopId, long jobId) => Task.CompletedTask;

    // Tags
    public Task<List<WorkshopTagView>> FindAll(long userId, int gameVersionId) =>
        Task.FromResult(tags.Where(t => t.UserId == userId && t.GameVersionId == gameVersionId).Select(TagView).ToList());

    Task<WorkshopTag?> IWorkshopTagRepository.FindOwned(long userId, long tagId) =>
        Task.FromResult(tags.FirstOrDefault(t => t.Id == tagId && t.UserId == userId)?.Tag);

    Task<bool> IWorkshopTagRepository.ExistsWithName(long userId, int gameVersionId, string? name) =>
        Task.FromResult(tags.Any(t => t.UserId == userId && t.GameVersionId == gameVersionId && t.Tag.Name == name));

    Task<bool> IWorkshopTagRepository.ExistsOtherWithName(long userId, long tagId, string? name)
    {
        var current = tags.FirstOrDefault(t => t.Id == tagId && t.UserId == userId);
        return Task.FromResult(current is not null && tags.Any(t =>
            t.UserId == userId && t.GameVersionId == current.GameVersionId && t.Tag.Name == name && t.Id != tagId));
    }

    public Task<long> Create(long userId, int gameVersionId, WorkshopTag tag)
    {
        var id = nextId++;
        tags.Add(new StoredTag(id, userId, gameVersionId, WorkshopTag.Rehydrate(id, tag.Name, tag.Color)));
        return Task.FromResult(id);
    }

    public Task Update(long userId, WorkshopTag tag)
    {
        var index = tags.FindIndex(t => t.Id == tag.Id && t.UserId == userId);
        tags[index] = tags[index] with { Tag = tag };
        return Task.CompletedTask;
    }

    Task IWorkshopTagRepository.Delete(long userId, long tagId)
    {
        tags.RemoveAll(t => t.Id == tagId && t.UserId == userId);
        foreach (var workshop in workshops) workshop.TagIds.Remove(tagId);
        return Task.CompletedTask;
    }

    // Reader
    public Task<List<WorkshopView>> ListOwned(long userId, int gameVersionId) =>
        Task.FromResult(workshops.Where(w => w.UserId == userId && w.GameVersionId == gameVersionId)
            .OrderByDescending(w => w.Workshop.Pinned).ThenBy(w => w.Workshop.Name, StringComparer.Ordinal)
            .Select(View).ToList());

    public Task<WorkshopView> GetOwned(long userId, long workshopId) =>
        Task.FromResult(View(workshops.Single(w => w.Id == workshopId && w.UserId == userId)));

    public Task<WorkshopDetailView?> GetDetail(long viewerUserId, long workshopId, int gameVersionId)
    {
        var stored = workshops.FirstOrDefault(w => w.Id == workshopId && w.GameVersionId == gameVersionId);
        return Task.FromResult(stored is null ? null : new WorkshopDetailView(stored.Workshop.Name, [], [], [], [], stored.UserId == viewerUserId));
    }

    public Task<List<WorkshopItemView>> GetItems(long workshopId, IReadOnlyCollection<long> workshopItemIds) =>
        Task.FromResult(new List<WorkshopItemView>());

    public Task<List<ItemView>> SearchCraftableItems(int gameVersionId, string gameVersionCode, long workshopId, string? query) =>
        Task.FromResult(new List<ItemView>());

    private WorkshopView View(StoredWorkshop stored) => new(
        stored.Id, stored.Workshop.Name, stored.Workshop.Active,
        tags.Where(t => stored.TagIds.Contains(t.Id)).Select(TagView).ToList(),
        [], stored.Workshop.Pinned, [], [], []);

    private static WorkshopTagView TagView(StoredTag stored) => new(stored.Id, stored.Tag.Name, stored.Tag.Color);
}
