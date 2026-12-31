using Tools.Api.Modules.EliteDangerous.Markets.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

// Un système habité et ce qu'on en garde. Powerplay : null s'il n'en a pas.
public sealed record PopulatedSystem(SystemPowerplay? Powerplay, IReadOnlyList<Station> Stations, IReadOnlyList<StationMarket> Markets);
