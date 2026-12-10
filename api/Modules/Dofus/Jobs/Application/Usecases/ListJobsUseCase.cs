using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Jobs.Application.Ports;
using Tools.Api.Modules.Dofus.Jobs.Application.Views;

namespace Tools.Api.Modules.Dofus.Jobs.Application.Usecases;

public sealed class ListJobsUseCase(
    UseCaseAuthorizer authorizer,
    IJobRepository jobRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task<List<JobView>> Execute(int gameVersionId)
    {
        return jobRepository.FindAllByGameVersionId(gameVersionId);
    }
}
