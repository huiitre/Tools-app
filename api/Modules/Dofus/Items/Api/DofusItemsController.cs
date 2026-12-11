using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Dofus.Items.Application.Usecases;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Api;

[ApiController]
[Route("dofus/item")]
public class DofusItemsController : ControllerBase
{
    // Objets d'une liste d'asset_id, sous la forme assetIds=1,2,3 ou assetIds=1&assetIds=2 (comme Spring).
    [HttpGet("metadata/batch")]
    public Task<List<ItemLightView>> GetMetadata(
        [FromServices] GetItemsMetadataUseCase getItemsMetadataUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId,
        [FromQuery] string[]? assetIds
    )
    {
        return getItemsMetadataUseCase.Execute(gameVersionId, ParseIds(assetIds));
    }

    [HttpPost("prices")]
    public Task<List<ItemPriceView>> GetPrices(
        [FromServices] GetItemPricesUseCase getItemPricesUseCase,
        [FromHeader(Name = DofusHeaders.GameServerId), BindRequired] int gameServerId,
        ItemPricesRequest request
    )
    {
        return getItemPricesUseCase.Execute(gameServerId, request.ItemIds ?? []);
    }

    // source=capture : prix capturés par le sniffer, enregistrés au nom du compte de capture.
    [HttpPut("prices/batch")]
    public async Task<IActionResult> UpdatePrices(
        [FromServices] UpdateItemPricesUseCase updateItemPricesUseCase,
        [FromHeader(Name = DofusHeaders.GameServerId), BindRequired] int gameServerId,
        [FromQuery] string? source,
        List<ItemPriceUpdate> prices
    )
    {
        await updateItemPricesUseCase.Execute(gameServerId, source, prices);

        return Ok();
    }

    public sealed record ItemPricesRequest(List<long>? ItemIds);

    private static List<long> ParseIds(string[]? values)
    {
        var ids = new List<long>();
        foreach (var part in (values ?? []).OfType<string>().SelectMany(value => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
        {
            if (!long.TryParse(part, out var id)) throw AppException.Validation("ASSET_IDS_INVALID", "Les identifiants d'objets doivent être des nombres");
            ids.Add(id);
        }
        return ids;
    }
}
