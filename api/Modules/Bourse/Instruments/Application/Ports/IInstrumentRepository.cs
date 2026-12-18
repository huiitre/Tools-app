using Tools.Api.Modules.Bourse.Instruments.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Ports;

// Instruments partagés et liste suivie par chaque utilisateur.
public interface IInstrumentRepository
{
    Task<Instrument?> FindByIsin(string isin);
    Task<List<Instrument>> FindByIds(IReadOnlyCollection<long> instrumentIds);
    Task<List<Instrument>> FindFollowedByUserId(long userId);

    // Instruments qui ont au moins un utilisateur : suivis, ou rattachés à un libellé de relevé.
    Task<List<Instrument>> FindAllInUse();

    Task<long> Create(Instrument instrument);
    Task Follow(long userId, long instrumentId);
    Task<bool> Unfollow(long userId, long instrumentId);
}
