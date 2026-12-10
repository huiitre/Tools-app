using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Catalogue.Application.Ports;
using Tools.Api.Modules.Dofus.Catalogue.Application.Views;
using Tools.Api.Modules.Dofus.Game.Application.Ports;

namespace Tools.Api.Modules.Dofus.Catalogue.Application.Usecases;

public sealed class SearchCatalogueUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository,
    ICatalogueRepository catalogueRepository
) : SecuredUseCase(authorizer)
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<CatalogueSearchView> Execute(int gameServerId, string? q, int? page, int? pageSize, string? sort, bool descending)
    {
        var gameVersion = await gameRepository.FindVersionByServerId(gameServerId)
            ?? throw CatalogueErrors.GameServerNotFound();

        var query = new CatalogueSearchQuery(
            string.IsNullOrWhiteSpace(q) ? null : q,
            page is null or < 1 ? 1 : page.Value,
            pageSize is null or < 1 ? DefaultPageSize : Math.Min(pageSize.Value, MaxPageSize),
            sort,
            descending);

        var items = await catalogueRepository.Search(query, gameVersion.Id, gameVersion.Code);
        var total = await catalogueRepository.Count(query.Q, gameVersion.Id);
        var lastPage = (int)Math.Max(1, Math.Ceiling((double)total / query.PageSize));

        return new CatalogueSearchView(
            CatalogueColumns.All,
            items,
            query.Page,
            query.PageSize,
            total,
            query.Page > 1 ? query.Page - 1 : null,
            query.Page < lastPage ? query.Page + 1 : null,
            query.Page < lastPage ? lastPage : null);
    }
}
