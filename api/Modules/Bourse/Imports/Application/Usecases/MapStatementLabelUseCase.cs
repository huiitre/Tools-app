using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Bourse.Imports.Application.Services;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Application.Services;
using Tools.Api.Modules.Bourse.Instruments.Application.Views;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Imports.Application.Usecases;

public sealed record MapStatementLabelCommand(string? Broker, string? Label, string? Isin);

// Rattache un libellé de relevé à un instrument (par ISIN), une fois pour tous les imports
// suivants. L'instrument rejoint la liste suivie de l'appelant.
public sealed class MapStatementLabelUseCase(
    UseCaseAuthorizer authorizer,
    BrokerStatementReaders readers,
    InstrumentRegistry instrumentRegistry,
    InstrumentPriceSynchronizer priceSynchronizer,
    IInstrumentRepository instrumentRepository,
    IInstrumentPriceRepository priceRepository,
    ILabelMappingRepository labelMappingRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<InstrumentView> Execute(MapStatementLabelCommand command, CancellationToken cancellationToken)
    {
        var broker = (command.Broker ?? "").Trim().ToUpperInvariant();
        if (!readers.Supports(broker)) throw BourseErrors.BrokerUnsupported(broker);

        var label = command.Label?.Trim();
        if (string.IsNullOrEmpty(label) || label.Length > 255)
            throw AppException.Validation("BOURSE_LABEL_INVALID", "Le libellé est obligatoire (255 caractères au plus).");

        var instrument = await instrumentRegistry.FindOrCreate(command.Isin ?? "", cancellationToken);
        var instrumentId = instrument.Id!.Value;

        await using (var transaction = await transactionManager.BeginAsync())
        {
            await labelMappingRepository.Upsert(CurrentUser.UserId, broker, label, instrumentId);
            await instrumentRepository.Follow(CurrentUser.UserId, instrumentId);
            await transaction.CommitAsync();
        }

        await priceSynchronizer.TrySync(instrument, cancellationToken);

        var ranges = await priceRepository.FindRanges([instrumentId]);
        return InstrumentView.From(instrument, ranges.GetValueOrDefault(instrumentId));
    }
}
