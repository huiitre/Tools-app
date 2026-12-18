using Tools.Api.Modules.Bourse.Analysis.Application.Views;
using Tools.Api.Modules.Bourse.Contributions.Application.Ports;
using Tools.Api.Modules.Bourse.Contributions.Application.Services;
using Tools.Api.Modules.Bourse.Contributions.Application.Views;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Contributions.Application.Usecases;

public sealed class ListMyMonthlyContributionsUseCase(
    UseCaseAuthorizer authorizer,
    IMonthlyContributionRepository contributionRepository,
    IInstrumentRepository instrumentRepository,
    MonthlyContributionCipher cipher
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<List<MonthlyContributionView>> Execute()
    {
        var contributions = (await contributionRepository.FindByUserId(CurrentUser.UserId)).Select(cipher.Decrypt).ToList();
        var instruments = (await instrumentRepository.FindByIds(contributions.Select(c => c.InstrumentId).ToList()))
            .ToDictionary(i => i.Id!.Value);

        return contributions
            .Select(c => new MonthlyContributionView(
                new InstrumentRefView(c.InstrumentId, instruments[c.InstrumentId].Isin, instruments[c.InstrumentId].Name), c.Amount))
            .OrderBy(v => v.Instrument.Name)
            .ToList();
    }
}
