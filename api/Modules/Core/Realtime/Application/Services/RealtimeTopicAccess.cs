using Tools.Api.Modules.Core.Security.Application.Ports;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Realtime.Application.Services;

public sealed class RealtimeTopicAccess(IEnumerable<RealtimeTopic> topics)
{
    // Faux aussi pour un sujet inconnu : le front choisit le code, le serveur ne crée jamais de groupe à sa demande.
    public bool CanFollow(string topicCode, CurrentUser? user) =>
        user is not null && topics.Any(topic => topic.Code == topicCode && user.RoleIn(topic.Module) is { } role && role.HasAtLeast(topic.MinRole));
}
