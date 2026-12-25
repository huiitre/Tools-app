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
  IFootfallSource(["IFootfallSource"])
  IKnownBodiesSource(["IKnownBodiesSource"])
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
  SpanshJob["SpanshJob"]
  SpanshKnownBodiesSource["SpanshKnownBodiesSource"]
  end
  EdGalaxyDataFootfallSource -.-> IFootfallSource
  EdsmKnownBodiesSource -.-> IKnownBodiesSource
  GalaxyController --> GetBodiesFootfallUseCase
  GalaxyController --> GetKnownBodiesUseCase
  GetBodiesFootfallUseCase --> GalaxyOptions
  GetBodiesFootfallUseCase --> IFootfallSource
  GetKnownBodiesUseCase --> IKnownBodiesSource
  SpanshKnownBodiesSource -.-> IKnownBodiesSource
```
