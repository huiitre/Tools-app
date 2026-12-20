using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Application.Usecases;

public sealed class GetExobioHistoryUseCase(
    UseCaseAuthorizer authorizer,
    IExobioHistoryRepository exobioHistoryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    // Période [from, to[ : l'onglet Statistiques charge tout l'historique (quelques milliers de lignes par an).
    public Task<ExobioHistoryView> Execute(DateTime from, DateTime to)
    {
        if (to <= from) throw AppException.Validation("EXOBIO_PERIOD_INVALID", "La fin de la période doit suivre son début.");

        return exobioHistoryRepository.FindHistory(CurrentUser.UserId, from, to);
    }
}
