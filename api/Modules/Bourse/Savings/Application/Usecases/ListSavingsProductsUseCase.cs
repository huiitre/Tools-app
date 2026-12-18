using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Savings.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Application.Views;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Savings.Application.Usecases;

public sealed class ListSavingsProductsUseCase(
    UseCaseAuthorizer authorizer,
    ISavingsRepository savingsRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<List<SavingsProductView>> Execute()
    {
        var today = BourseCalendar.Today();
        return (await savingsRepository.FindAllProducts()).Select(p => SavingsProductView.From(p, today)).ToList();
    }
}
