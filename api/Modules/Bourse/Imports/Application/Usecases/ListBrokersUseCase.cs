using Tools.Api.Modules.Bourse.Imports.Application.Services;
using Tools.Api.Modules.Bourse.Imports.Application.Views;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Imports.Application.Usecases;

// Courtiers dont le relevé sait être lu.
public sealed class ListBrokersUseCase(
    UseCaseAuthorizer authorizer,
    BrokerStatementReaders readers
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public List<BrokerView> Execute() =>
        readers.All.Select(r => new BrokerView(r.Broker, r.DisplayName)).OrderBy(b => b.Name).ToList();
}
