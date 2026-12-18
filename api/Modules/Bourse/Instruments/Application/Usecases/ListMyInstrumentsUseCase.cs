using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Application.Views;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Usecases;

public sealed class ListMyInstrumentsUseCase(
    UseCaseAuthorizer authorizer,
    IInstrumentRepository instrumentRepository,
    IInstrumentPriceRepository priceRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<List<InstrumentView>> Execute()
    {
        var instruments = await instrumentRepository.FindFollowedByUserId(CurrentUser.UserId);
        var ranges = await priceRepository.FindRanges(instruments.Select(i => i.Id!.Value).ToList());

        return instruments
            .Select(i => InstrumentView.From(i, ranges.GetValueOrDefault(i.Id!.Value)))
            .ToList();
    }
}
