using Tools.Api.Modules.Bourse.Accounts.Domain;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Ports;

// Chaque méthode porte le userId : le compte d'un autre est introuvable.
public interface IAccountRepository
{
    Task<List<Account>> FindAllByUserId(long userId);
    Task<Account?> FindByIdAndUserId(long accountId, long userId);

    Task<long> Create(long userId, Account account);
    Task<bool> Delete(long accountId, long userId);
}
