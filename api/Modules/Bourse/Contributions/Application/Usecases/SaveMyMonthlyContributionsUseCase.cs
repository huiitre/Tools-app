using Tools.Api.Modules.Bourse.Analysis.Application.Views;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Contributions.Application.Ports;
using Tools.Api.Modules.Bourse.Contributions.Application.Services;
using Tools.Api.Modules.Bourse.Contributions.Application.Views;
using Tools.Api.Modules.Bourse.Contributions.Domain;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Contributions.Application.Usecases;

// Remplace tous les versements mensuels prévus de l'appelant ; une liste vide les supprime.
public sealed class SaveMyMonthlyContributionsUseCase(
    UseCaseAuthorizer authorizer,
    IMonthlyContributionRepository contributionRepository,
    IInstrumentRepository instrumentRepository,
    MonthlyContributionCipher cipher,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<List<MonthlyContributionView>> Execute(IReadOnlyList<MonthlyContribution>? contributions)
    {
        contributions ??= [];
        MonthlyContribution.Validate(contributions);

        // Seuls les instruments suivis par l'appelant peuvent recevoir un versement.
        var followed = (await instrumentRepository.FindFollowedByUserId(CurrentUser.UserId)).ToDictionary(i => i.Id!.Value);
        if (contributions.Any(c => !followed.ContainsKey(c.InstrumentId)))
            throw BourseErrors.InstrumentNotFollowed();

        await using (var transaction = await transactionManager.BeginAsync())
        {
            await contributionRepository.ReplaceAll(CurrentUser.UserId, contributions.Select(cipher.Encrypt).ToList());
            await transaction.CommitAsync();
        }

        return contributions
            .Select(c => new MonthlyContributionView(
                new InstrumentRefView(c.InstrumentId, followed[c.InstrumentId].Isin, followed[c.InstrumentId].Name), c.Amount))
            .OrderBy(v => v.Instrument.Name)
            .ToList();
    }
}
