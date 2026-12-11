using Tools.Api.Modules.Dofus.Sync.Application.Data;

namespace Tools.Api.Modules.Dofus.Sync.Application.Ports;

// Fichiers de l'extracteur communs aux deux versions du jeu.
public interface IDofusSyncDataProvider
{
    Task<List<ItemTypeSyncData>> FetchItemTypes();
    Task<List<DofusItemSyncData>> FetchItems();
    Task<List<RecipeSyncData>> FetchRecipes();
}

// Dofus 3 : noms résolus dans languages/fr.json, et données absentes de Retro.
public interface IDofus3SyncDataProvider : IDofusSyncDataProvider
{
    Task<List<AlmanaxSyncData>> FetchAlmanax();
    Task<List<AreaSyncData>> FetchAreas();
    Task<List<SubareaSyncData>> FetchSubareas();
    Task<List<MonsterSyncData>> FetchMonsters();
    Task<List<BreedSyncData>> FetchBreeds();
    Task<List<JobSyncData>> FetchJobs();
}

public interface IRetroSyncDataProvider : IDofusSyncDataProvider;

// Une image n'est enregistrée que si son fichier existe sur le CDN des assets.
public interface IDofusImageChecker
{
    Task<Dictionary<long, ImageAvailability>> ItemImages(IReadOnlyCollection<long> iconIds, string gameVersionCode);
    Task<Dictionary<long, ImageAvailability>> MonsterImages(IReadOnlyCollection<long> iconIds);
    Task<HashSet<long>> ExistingBreedHeads(IReadOnlyCollection<long> iconIds);
}
