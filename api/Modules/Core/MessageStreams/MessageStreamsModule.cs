using Tools.Api.Modules.Core.MessageStreams.Application.Ports;
using Tools.Api.Modules.Core.MessageStreams.Infrastructure;

namespace Tools.Api.Modules.Core.MessageStreams;

// Écoute de flux publics en continu ; chaque module décide quoi écouter et quoi faire des messages.
public static class MessageStreamsModule
{
    public static IHostApplicationBuilder AddMessageStreamsModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSingleton<IMessageStreamListener, NetMqMessageStreamListener>();
        return builder;
    }
}
