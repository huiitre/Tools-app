using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Contributions.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Usecases;

// Retire un instrument de la liste de l'appelant, avec son versement mensuel prévu. Ses opérations et ses cours sont conservés.
public sealed class UnfollowInstrumentUseCase(
    UseCaseAuthorizer authorizer,
    IInstrumentRepository instrumentRepository,
    IMonthlyContributionRepository contributionRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task Execute(long instrumentId)
    {
        await using var transaction = await transactionManager.BeginAsync();
        if (!await instrumentRepository.Unfollow(CurrentUser.UserId, instrumentId))
            throw BourseErrors.InstrumentNotFollowed();
        await contributionRepository.DeleteByInstrument(CurrentUser.UserId, instrumentId);
        await transaction.CommitAsync();
    }
}
