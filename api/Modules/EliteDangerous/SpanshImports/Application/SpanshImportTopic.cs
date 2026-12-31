using Tools.Api.Modules.Core.Realtime.Application;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application;

// Avancement de l'import, suivi en direct par les administrateurs du module.
public static class SpanshImportTopic
{
    public static readonly RealtimeTopic Topic = new("elite.spansh-import", ModuleCode.EliteDangerous, RoleCode.Admin);

    public const string ProgressEvent = "EliteDangerous.SpanshImportProgress";
}
