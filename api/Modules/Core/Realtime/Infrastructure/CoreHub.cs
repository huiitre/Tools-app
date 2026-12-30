using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Tools.Api.Modules.Core.Realtime.Application.Services;
using Tools.Api.Modules.Core.Security.Infrastructure;

namespace Tools.Api.Modules.Core.Realtime.Infrastructure;

// Point de connexion temps réel unique du Core : chaque utilisateur connecté rejoint son
// groupe à la connexion, et tout module (notifications aujourd'hui, un autre demain) pousse
// vers ce groupe via IRealtimePublisher — jamais directement via ce Hub.
[Authorize]
public sealed class CoreHub(RealtimeTopicAccess topicAccess) : Hub
{
    public static string GroupName(long userId) => $"user:{userId}";

    public static string TopicGroupName(string topicCode) => $"topic:{topicCode}";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(JwtClaims.Subject);
        if (userId is not null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(long.Parse(userId)));
        }

        await base.OnConnectedAsync();
    }

    // Appelés par le front quand une page a besoin d'un sujet, puis quand elle n'en a plus besoin. À refaire après une
    // reconnexion : SignalR oublie les groupes d'une connexion perdue.
    public Task FollowTopic(string topicCode) =>
        topicAccess.CanFollow(topicCode, HttpCurrentUserProvider.Read(Context.User))
            ? Groups.AddToGroupAsync(Context.ConnectionId, TopicGroupName(topicCode))
            : throw new HubException("Sujet inconnu ou module non ouvert.");

    public Task UnfollowTopic(string topicCode) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, TopicGroupName(topicCode));
}
