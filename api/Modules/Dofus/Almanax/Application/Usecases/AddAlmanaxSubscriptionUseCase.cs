using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Usecases;

// Un abonnement par almanax ; la date est celle du jour choisi dans le calendrier.
public sealed class AddAlmanaxSubscriptionUseCase(
    UseCaseAuthorizer authorizer,
    IAlmanaxReader almanaxReader,
    IAlmanaxSubscriptionRepository subscriptionRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long? almanaxId, DateOnly? date)
    {
        var userId = CurrentUser.UserId;
        if (almanaxId is null || !await almanaxReader.Exists(almanaxId.Value))
            throw AppException.NotFound("ALMANAX_NOT_FOUND", "ALMANAX_NOT_FOUND");
        if (date is null) throw AppException.Validation("ALMANAX_DATE_REQUIRED", "ALMANAX_DATE_REQUIRED");
        if (await subscriptionRepository.Exists(userId, almanaxId.Value))
            throw AppException.Conflict("ALMANAX_ALREADY_SUBSCRIBED", "ALMANAX_ALREADY_SUBSCRIBED");

        await using var transaction = await transactionManager.BeginAsync();
        await subscriptionRepository.Add(userId, almanaxId.Value, date.Value);
        await transaction.CommitAsync();
    }
}
