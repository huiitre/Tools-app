using Tools.Api.Modules.Core.Realtime.Application;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application;

// Changements de Powerplay relevés sur EDDN, reçus par les pages qui affichent des systèmes.
public static class PowerplayTopic
{
    public static readonly RealtimeTopic Topic = new("elite.powerplay", ModuleCode.EliteDangerous);

    public const string ChangedEvent = "EliteDangerous.PowerplayChanged";
}
