using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Usecases;

// État de l'écoute d'EDDN, pour les administrateurs du module.
public sealed class GetEddnStatusUseCase(
    UseCaseAuthorizer authorizer,
    EddnActivity activity,
    IOptions<EddnOptions> options) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Admin;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public EddnStatusView Execute() => activity.Read(options.Value.Enabled, DateTime.UtcNow);
}
