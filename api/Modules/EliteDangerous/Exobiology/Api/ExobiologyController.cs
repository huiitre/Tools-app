using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Views;
using Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Api;

// Historique d'exobiologie envoyé par Tools (Electron) depuis le journal du jeu : prélèvements, ventes, morts.
// Chaque route accepte un lot d'un même commandant et peut être rejouée : les lignes déjà connues sont ignorées.
[ApiController]
[Route("elite-dangerous/exobiology")]
public class ExobiologyController : ControllerBase
{
    // Période [from, to[ en UTC ; l'onglet Statistiques demande tout l'historique.
    [HttpGet("history")]
    public Task<ExobioHistoryView> GetHistory(
        [FromServices] GetExobioHistoryUseCase getExobioHistoryUseCase,
        [FromQuery, Required] DateTime from,
        [FromQuery, Required] DateTime to
    )
    {
        return getExobioHistoryUseCase.Execute(from.ToUniversalTime(), to.ToUniversalTime());
    }

    [HttpPost("samples")]
    public async Task<RecordedResponse> RecordSamples(
        [FromServices] RecordSamplesUseCase recordSamplesUseCase,
        [Required] ExobioBatchRequest<ExobioSampleRequest> request
    )
    {
        var samples = request.Items.Select(item => ExobioSample.Create(
            item.SampledAt,
            item.ScanType,
            item.Species(),
            item.SystemAddress,
            item.SystemName,
            item.BodyId,
            item.BodyName,
            item.ExpectedValue,
            item.BonusExpected)).ToList();

        return new RecordedResponse(await recordSamplesUseCase.Execute(request.Commander.ToDomain(), samples));
    }

    [HttpPost("sales")]
    public async Task<RecordedResponse> RecordSales(
        [FromServices] RecordSalesUseCase recordSalesUseCase,
        [Required] ExobioBatchRequest<ExobioSaleRequest> request
    )
    {
        var sales = request.Items.Select(item => ExobioSale.Create(
            item.SoldAt,
            item.MarketId,
            item.StationName,
            item.LineIndex,
            item.Species(),
            item.Value,
            item.Bonus)).ToList();

        return new RecordedResponse(await recordSalesUseCase.Execute(request.Commander.ToDomain(), sales));
    }

    [HttpPost("deaths")]
    public async Task<RecordedResponse> RecordDeaths(
        [FromServices] RecordDeathsUseCase recordDeathsUseCase,
        [Required] ExobioBatchRequest<ExobioDeathRequest> request
    )
    {
        var deaths = request.Items.Select(item => ExobioDeath.Create(
            item.DiedAt,
            item.LostCount,
            item.LostExpectedValue)).ToList();

        return new RecordedResponse(await recordDeathsUseCase.Execute(request.Commander.ToDomain(), deaths));
    }
}

// DTO entrants : ASP.NET applique ces règles avant d'appeler l'action.
public sealed record ExobioBatchRequest<TItem>(
    [Required] CommanderRequest Commander,
    [Required] List<TItem> Items);

public sealed record CommanderRequest(
    [Required, MaxLength(32)] string Fid,
    [Required, MaxLength(255)] string Name)
{
    public Commander ToDomain() => Commander.Create(Fid, Name);
}

public sealed record ExobioSampleRequest(
    DateTime SampledAt,
    [Required] string ScanType,
    [Required, MaxLength(255)] string GenusSymbol,
    [Required, MaxLength(255)] string SpeciesSymbol,
    [Required, MaxLength(255)] string SpeciesName,
    [Required, MaxLength(255)] string VariantSymbol,
    [Required, MaxLength(255)] string VariantName,
    long SystemAddress,
    [MaxLength(255)] string? SystemName,
    int BodyId,
    [MaxLength(255)] string? BodyName,
    long ExpectedValue,
    bool BonusExpected)
{
    public OrganicSpecies Species() => new(GenusSymbol, SpeciesSymbol, SpeciesName, VariantSymbol, VariantName);
}

public sealed record ExobioSaleRequest(
    DateTime SoldAt,
    long MarketId,
    [MaxLength(255)] string? StationName,
    int LineIndex,
    [Required, MaxLength(255)] string GenusSymbol,
    [Required, MaxLength(255)] string SpeciesSymbol,
    [Required, MaxLength(255)] string SpeciesName,
    [Required, MaxLength(255)] string VariantSymbol,
    [Required, MaxLength(255)] string VariantName,
    long Value,
    long Bonus)
{
    public OrganicSpecies Species() => new(GenusSymbol, SpeciesSymbol, SpeciesName, VariantSymbol, VariantName);
}

public sealed record ExobioDeathRequest(
    DateTime DiedAt,
    int LostCount,
    long LostExpectedValue);

// Nombre de lignes ajoutées ; les lignes déjà enregistrées ne comptent pas.
public sealed record RecordedResponse(int Inserted);
