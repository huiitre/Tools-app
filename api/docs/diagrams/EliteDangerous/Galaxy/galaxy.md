# EliteDangerous / Galaxy

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  GalaxyController["GalaxyController"]
  end
  subgraph Application
  BodyFootfallView["BodyFootfallView"]
  GalaxyOptions["GalaxyOptions"]
  GalaxySourceUnavailableException["GalaxySourceUnavailableException"]
  GetBodiesFootfallUseCase["GetBodiesFootfallUseCase"]
  GetKnownBodiesUseCase["GetKnownBodiesUseCase"]
  GetNearestInhabitedSystemUseCase["GetNearestInhabitedSystemUseCase"]
  IFootfallSource(["IFootfallSource"])
  IInhabitedSystemSource(["IInhabitedSystemSource"])
  IKnownBodiesSource(["IKnownBodiesSource"])
  InhabitedSystemView["InhabitedSystemView"]
  KnownBodyView["KnownBodyView"]
  KnownParentView["KnownParentView"]
  KnownShareView["KnownShareView"]
  KnownSystemView["KnownSystemView"]
  end
  subgraph Infrastructure
  EdGalaxyDataFootfallSource["EdGalaxyDataFootfallSource"]
  EdsmKnownBodiesSource["EdsmKnownBodiesSource"]
  EdsmStyleBodyReader["EdsmStyleBodyReader"]
  GalaxyHttp["GalaxyHttp"]
  SpanshInhabitedSystemSource["SpanshInhabitedSystemSource"]
  SpanshJob["SpanshJob"]
  SpanshKnownBodiesSource["SpanshKnownBodiesSource"]
  end
  EdGalaxyDataFootfallSource -.-> IFootfallSource
  EdsmKnownBodiesSource -.-> IKnownBodiesSource
  GalaxyController --> GetBodiesFootfallUseCase
  GalaxyController --> GetKnownBodiesUseCase
  GalaxyController --> GetNearestInhabitedSystemUseCase
  GetBodiesFootfallUseCase --> GalaxyOptions
  GetBodiesFootfallUseCase --> IFootfallSource
  GetKnownBodiesUseCase --> IKnownBodiesSource
  GetNearestInhabitedSystemUseCase --> IInhabitedSystemSource
  SpanshInhabitedSystemSource -.-> IInhabitedSystemSource
  SpanshKnownBodiesSource -.-> IKnownBodiesSource
```
