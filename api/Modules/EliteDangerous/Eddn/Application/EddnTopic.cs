using Tools.Api.Modules.Core.Realtime.Application;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Application;

// Ce que les pages Elite reçoivent en direct.
public static class EddnTopic
{
    public static readonly RealtimeTopic Topic = new("elite.eddn", ModuleCode.EliteDangerous);

    public const string ActivityEvent = "EliteDangerous.EddnActivity";
}
