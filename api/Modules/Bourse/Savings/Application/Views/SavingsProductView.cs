using Tools.Api.Modules.Bourse.Savings.Domain;

namespace Tools.Api.Modules.Bourse.Savings.Application.Views;

public sealed record SavingsRateView(DateOnly EffectiveFrom, decimal Rate);

public sealed record SavingsProductView(string Code, string Name, decimal CurrentRate, List<SavingsRateView> Rates)
{
    // Taux les plus récents d'abord.
    public static SavingsProductView From(SavingsProduct product, DateOnly today) => new(
        product.Code,
        product.Name,
        product.CurrentRate(today),
        product.Rates.OrderByDescending(r => r.EffectiveFrom).Select(r => new SavingsRateView(r.EffectiveFrom, r.Rate)).ToList());
}
