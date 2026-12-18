using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Application.Services;
using Tools.Api.Modules.Bourse.Instruments.Application.Views;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Usecases;

// Ajoute un instrument à la liste de l'appelant, par son ISIN. Un instrument encore inconnu est
// créé d'après la source des cours ; ses cours sont complétés aussitôt.
public sealed class FollowInstrumentUseCase(
    UseCaseAuthorizer authorizer,
    InstrumentRegistry instrumentRegistry,
    InstrumentPriceSynchronizer priceSynchronizer,
    IInstrumentRepository instrumentRepository,
    IInstrumentPriceRepository priceRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<InstrumentView> Execute(string? isin, CancellationToken cancellationToken)
    {
        var instrument = await instrumentRegistry.FindOrCreate(isin ?? "", cancellationToken);
        var instrumentId = instrument.Id!.Value;

        await using (var transaction = await transactionManager.BeginAsync())
        {
            await instrumentRepository.Follow(CurrentUser.UserId, instrumentId);
            await transaction.CommitAsync();
        }

        await priceSynchronizer.TrySync(instrument, cancellationToken);

        var ranges = await priceRepository.FindRanges([instrumentId]);
        return InstrumentView.From(instrument, ranges.GetValueOrDefault(instrumentId));
    }
}
