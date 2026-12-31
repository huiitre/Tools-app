using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Usecases;

// Arrête l'import en cours ; ce qui est déjà enregistré reste. Sans effet si rien ne tourne.
public sealed class CancelSpanshImportUseCase(UseCaseAuthorizer authorizer, SpanshImportRunner runner) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Admin;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public void Execute() => runner.Cancel();
}
