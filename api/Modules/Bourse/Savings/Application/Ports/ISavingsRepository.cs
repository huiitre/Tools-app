using Tools.Api.Modules.Bourse.Savings.Domain;

namespace Tools.Api.Modules.Bourse.Savings.Application.Ports;

public interface ISavingsRepository
{
    Task<List<SavingsProduct>> FindAllProducts();
    Task<bool> ProductExists(string code);

    // Remplace le taux si la date d'effet existe déjà.
    Task UpsertRate(string productCode, SavingsRate rate);
}
