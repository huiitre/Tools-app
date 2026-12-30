using Tools.Api.Modules.EliteDangerous.Eddn.Domain;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;

// Traitement d'un ou plusieurs types de messages EDDN. Un besoin (Powerplay, marchés…) = un traitement.
public interface IEddnMessageHandler
{
    bool Handles(string messageType);

    Task Handle(EddnMessage message);
}
