using System.Text;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;
using Tools.Api.Modules.Dofus.Sync.Application.Services;

namespace Tools.Api.Modules.Dofus.Sync.Application.Usecases;

// Recharge les données d'une version du jeu depuis les fichiers de l'extracteur publiés sur le CDN.
// Tous les fichiers sont lus avant la moindre écriture, puis tout se joue dans une seule transaction.
// Retro n'a que les types d'objets, les objets et les recettes.
public sealed class SyncDofusDataUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository,
    IDofus3SyncDataProvider dofus3DataProvider,
    IRetroSyncDataProvider retroDataProvider,
    DofusCatalogueSync catalogueSync,
    WorkshopRecipeAligner workshopRecipeAligner,
    ITransactionManager transactionManager,
    ILogger<SyncDofusDataUseCase> logger
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Tech;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    protected override ApiKeyScope? RequiredScope => ApiKeyScope.DofusSync;

    public async Task<DofusSyncResult> Execute(int gameVersionId)
    {
        var gameVersion = await gameRepository.FindVersionById(gameVersionId)
            ?? throw AppException.NotFound("GAME_VERSION_NOT_FOUND", $"Version du jeu introuvable : {gameVersionId}");

        var reports = gameVersion.Code switch
        {
            "dofus3" => await SyncDofus3(gameVersion.Id),
            "retro" => await SyncRetro(gameVersion.Id),
            _ => throw AppException.Validation("GAME_VERSION_UNSUPPORTED", $"Version du jeu non prise en charge : {gameVersion.Code}"),
        };
        return BuildResult(gameVersion.Id, gameVersion.Code, reports);
    }

    private async Task<List<SyncReport>> SyncDofus3(int gameVersionId)
    {
        var itemTypes = await dofus3DataProvider.FetchItemTypes();
        var items = await dofus3DataProvider.FetchItems();
        var almanax = await dofus3DataProvider.FetchAlmanax();
        var recipes = await dofus3DataProvider.FetchRecipes();
        var areas = await dofus3DataProvider.FetchAreas();
        var subareas = await dofus3DataProvider.FetchSubareas();
        var monsters = await dofus3DataProvider.FetchMonsters();
        var breeds = await dofus3DataProvider.FetchBreeds();
        var jobs = await dofus3DataProvider.FetchJobs();

        await using var transaction = await transactionManager.BeginAsync();
        List<SyncReport> reports =
        [
            await catalogueSync.SyncItemTypes(gameVersionId, itemTypes),
            await catalogueSync.SyncItems(gameVersionId, "dofus3", items),
            await catalogueSync.SyncAlmanax(gameVersionId, almanax),
            await catalogueSync.SyncRecipes(gameVersionId, recipes),
            await workshopRecipeAligner.Align(gameVersionId),
            await catalogueSync.SyncAreas(gameVersionId, areas),
            await catalogueSync.SyncSubareas(gameVersionId, subareas),
            await catalogueSync.SyncMonsters(gameVersionId, monsters),
            await catalogueSync.SyncBreeds(gameVersionId, breeds),
            await catalogueSync.SyncJobs(gameVersionId, jobs),
        ];
        await transaction.CommitAsync();
        return reports;
    }

    private async Task<List<SyncReport>> SyncRetro(int gameVersionId)
    {
        var itemTypes = await retroDataProvider.FetchItemTypes();
        var items = await retroDataProvider.FetchItems();
        var recipes = await retroDataProvider.FetchRecipes();

        await using var transaction = await transactionManager.BeginAsync();
        List<SyncReport> reports =
        [
            await catalogueSync.SyncItemTypes(gameVersionId, itemTypes),
            await catalogueSync.SyncItems(gameVersionId, "retro", items),
            await catalogueSync.SyncRecipes(gameVersionId, recipes),
            await workshopRecipeAligner.Align(gameVersionId),
        ];
        await transaction.CommitAsync();
        return reports;
    }

    // Même texte que le rapport de l'API Java, mais le détail d'une étape est toujours dans le corps
    // (Java l'écrivait dans un fichier du conteneur au-delà de 100 lignes, que personne ne lisait).
    private DofusSyncResult BuildResult(int gameVersionId, string gameVersionCode, List<SyncReport> reports)
    {
        var tag = gameVersionCode == "dofus3" ? "[DOFUS3][SYNC]" : "[RETRO][SYNC]";
        var body = new StringBuilder()
            .Append(tag).Append(" Rapport de synchronisation\n\n")
            .Append("Date              : ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append('\n')
            .Append("GameVersionId     : ").Append(gameVersionId).Append('\n')
            .Append("GameVersionCode   : ").Append(gameVersionCode).Append("\n\n");
        foreach (var report in reports)
        {
            body.Append(report.Label).Append('\n')
                .Append("Ajouts        : ").Append(report.Created.Count).Append('\n')
                .Append("Modifications : ").Append(report.Updated.Count).Append('\n');
            if (report.TotalChanges == 0) body.Append("Détails       : aucun changement\n\n");
            else body.Append('\n').Append(report.ToDetails()).Append('\n');
        }

        var created = reports.Sum(report => report.Created.Count);
        var updated = reports.Sum(report => report.Updated.Count);
        logger.LogInformation("{Tag} created={Created}, updated={Updated}", tag, created, updated);
        var subject = created + updated == 0 ? $"{tag}[OK] Aucun changement" : $"{tag} +{created} ~{updated}";
        return new DofusSyncResult(subject, body.ToString());
    }
}
