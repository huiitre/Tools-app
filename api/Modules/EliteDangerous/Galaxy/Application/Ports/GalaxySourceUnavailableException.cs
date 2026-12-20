namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

public sealed class GalaxySourceUnavailableException(string source, string reason)
    : Exception($"{source} indisponible : {reason}")
{
    public string Source => source;
}
