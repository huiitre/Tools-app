using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Usecases;

// Débit d'EDDN à l'ouverture d'une page ; la suite arrive par le temps réel.
public sealed class GetEddnActivityUseCase(
    UseCaseAuthorizer authorizer,
    EddnActivity activity,
    IOptions<EddnOptions> options) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public EddnActivityView Execute() => activity.ReadRate(options.Value.Enabled, DateTime.UtcNow);
}
