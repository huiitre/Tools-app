namespace Tools.Api.Modules.Core.MessageStreams.Application;

// Flux public à écouter. SilenceLimit : durée sans aucun message au-delà de laquelle la connexion est jugée morte.
public sealed record MessageStreamSource(string Address, TimeSpan SilenceLimit, int MaxMessageBytes);
