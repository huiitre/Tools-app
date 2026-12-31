using Tools.Api.Modules.EliteDangerous.Markets.Application.Services;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Services;

public sealed record SystemImportResult(int PowerplaySaved, int MarketsSaved, int Skipped);

// Enregistre un système lu chez Spansh avec les mêmes règles que les messages EDDN : un relevé plus récent en base est gardé.
public sealed class SystemImporter(PowerplayRecorder powerplayRecorder, MarketRecorder marketRecorder)
{
    // oldest : relevés antérieurs ignorés ; null : tout est pris.
    public async Task<SystemImportResult> Import(PopulatedSystem system, DateTime? oldest, DateTime utcNow)
    {
        var powerplaySaved = 0;
        var marketsSaved = 0;
        var skipped = 0;

        if (system.Powerplay is { } powerplay)
        {
            if (IsRecentEnough(powerplay.ObservedAt) && await powerplayRecorder.Record(powerplay, utcNow)) powerplaySaved++;
            else skipped++;
        }

        foreach (var station in system.Stations.Where(station => IsRecentEnough(station.ObservedAt)))
        {
            await marketRecorder.RecordStation(station, utcNow);
        }

        // Les fleet carriers ne sont jamais enregistrés : les compter comme ignorés fausserait le bilan.
        foreach (var market in system.Markets.Where(market => !FleetCarrierMarket.Is(market.MarketId)))
        {
            if (IsRecentEnough(market.ObservedAt) && await marketRecorder.RecordMarket(market, utcNow)) marketsSaved++;
            else skipped++;
        }

        return new SystemImportResult(powerplaySaved, marketsSaved, skipped);

        bool IsRecentEnough(DateTime observedAt) => oldest is null || observedAt >= oldest;
    }
}
