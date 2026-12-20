namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application;

// Section « EliteDangerous:Galaxy ». EDGalaxyData est un service bénévole sans limites publiées : désactivable ici.
public sealed class GalaxyOptions
{
    public const string SectionName = "EliteDangerous:Galaxy";

    public bool FootfallLookupEnabled { get; set; } = true;
}
