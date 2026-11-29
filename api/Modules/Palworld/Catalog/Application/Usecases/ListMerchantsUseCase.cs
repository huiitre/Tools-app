using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Application.Usecases;

// Les marchands, leurs offres et la devise dans laquelle ils vendent.
public sealed class ListMerchantsUseCase(
    UseCaseAuthorizer authorizer,
    IMerchantCatalogRepository merchantCatalogRepository
) : SecuredUseCase(authorizer)
{
    // Devises spéciales (arène, primes, médailles) : jamais vendues, donc sans nom ni icône côté
    // extracteur. Libellés en dur, prioritaires même si un objet du même identifiant existe — un
    // drop « DogCoin » porte un nom brut, pas le nom d'affichage voulu pour une devise.
    private static readonly Dictionary<string, string> CurrencyFallbackNames = new()
    {
        ["BattleTicket"] = "Ticket de combat",
        ["DogCoin"] = "Médaille de chien",
        ["BountyProof_1"] = "Preuve de prime"
    };

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public async Task<List<MerchantView>> Execute()
    {
        var merchants = await merchantCatalogRepository.FindAll();

        return merchants.Select(WithResolvedCurrency).ToList();
    }

    private static MerchantView WithResolvedCurrency(MerchantView merchant)
    {
        var currency = merchant.Currency;
        var hardcodedName = CurrencyFallbackNames.GetValueOrDefault(currency.ItemId);
        if (hardcodedName is null && currency.Name is not null) return merchant;

        return merchant with { Currency = currency with { Name = hardcodedName ?? currency.ItemId } };
    }
}
