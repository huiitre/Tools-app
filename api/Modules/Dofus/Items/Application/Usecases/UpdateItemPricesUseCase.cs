using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Catalogue.Application.Usecases;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Items.Domain;

namespace Tools.Api.Modules.Dofus.Items.Application.Usecases;

// Enregistre des prix dans l'ordre reçu : un objet envoyé deux fois garde le dernier prix.
public sealed class UpdateItemPricesUseCase(
    UseCaseAuthorizer authorizer,
    IItemPriceRepository itemPriceRepository,
    IGameRepository gameRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(int gameServerId, string? source, IReadOnlyList<ItemPriceUpdate>? prices)
    {
        var userId = PriceSources.Parse(source) == PriceSource.CAPTURE
            ? await itemPriceRepository.FindUserIdByEmail(PriceSources.CaptureAccountEmail)
                ?? throw new InvalidOperationException($"Compte de capture introuvable : {PriceSources.CaptureAccountEmail}")
            : CurrentUser.UserId;
        if (prices is null || prices.Count == 0) return;

        if (prices.Any(price => price is null || price.ItemId is null || price.Price is null))
            throw AppException.Validation("ITEM_PRICE_INVALID", "Chaque prix doit avoir un itemId et un price.");
        if (await gameRepository.FindVersionByServerId(gameServerId) is null)
            throw CatalogueErrors.GameServerNotFound();
        var itemIds = prices.Select(price => price.ItemId!.Value).Distinct().ToList();
        if (await itemPriceRepository.CountExistingItems(itemIds) != itemIds.Count)
            throw AppException.NotFound("ITEM_NOT_FOUND", "Objet introuvable.");

        await using var transaction = await transactionManager.BeginAsync();
        // Partie décimale tronquée, comme le faisait l'API Java.
        foreach (var price in prices)
            await itemPriceRepository.Save(price.ItemId!.Value, gameServerId, userId, (long)price.Price!.Value);
        await transaction.CommitAsync();
    }
}
