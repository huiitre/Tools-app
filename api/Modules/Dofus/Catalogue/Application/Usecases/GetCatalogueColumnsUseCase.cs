using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Dofus.Catalogue.Application.Views;

namespace Tools.Api.Modules.Dofus.Catalogue.Application.Usecases;

// Ouvert à tout compte connecté, sans droit sur le module Dofus (comme l'API Java).
public sealed class GetCatalogueColumnsUseCase(UseCaseAuthorizer authorizer) : SecuredUseCase(authorizer)
{
    public List<CatalogueColumnView> Execute() => CatalogueColumns.All;
}
