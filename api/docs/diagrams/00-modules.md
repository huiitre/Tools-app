# Dépendances entre sous-modules

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  Access["Access<br/>23 types"]
  Admin["Admin<br/>7 types"]
  Almanax["Almanax<br/>15 types"]
  AndroidApps["AndroidApps<br/>37 types"]
  Api["Api<br/>2 types"]
  ApiKeys["ApiKeys<br/>15 types"]
  AppLogs["AppLogs<br/>21 types"]
  Application["Application<br/>27 types"]
  Auth["Auth<br/>71 types"]
  Breeding["Breeding<br/>26 types"]
  Breeds["Breeds<br/>7 types"]
  Catalog["Catalog<br/>26 types"]
  Catalogue["Catalogue<br/>11 types"]
  Common["Common<br/>25 types"]
  Creatures["Creatures<br/>10 types"]
  Domain["Domain<br/>5 types"]
  Feedback["Feedback<br/>12 types"]
  Game["Game<br/>7 types"]
  GameServers["GameServers<br/>81 types"]
  Health["Health<br/>5 types"]
  Huihuistore["Huihuistore<br/>10 types"]
  Infrastructure["Infrastructure<br/>4 types"]
  ItemTypes["ItemTypes<br/>5 types"]
  Items["Items<br/>23 types"]
  Jobs["Jobs<br/>5 types"]
  Llm["Llm<br/>8 types"]
  Mail["Mail<br/>12 types"]
  Notifications["Notifications<br/>17 types"]
  Realtime["Realtime<br/>11 types"]
  RoadToRiches["RoadToRiches<br/>22 types"]
  Security["Security<br/>27 types"]
  ServerData["ServerData<br/>30 types"]
  Settings["Settings<br/>18 types"]
  Sync["Sync<br/>131 types"]
  Teams["Teams<br/>20 types"]
  Techniques["Techniques<br/>4 types"]
  TierList["TierList<br/>12 types"]
  Traits["Traits<br/>1 types"]
  Types["Types<br/>8 types"]
  Users["Users<br/>16 types"]
  Valorant["Valorant<br/>83 types"]
  Vpn["Vpn<br/>15 types"]
  WeightLogs["WeightLogs<br/>12 types"]
  Workshops["Workshops<br/>58 types"]
  Access --> Common
  Access --> Realtime
  Access --> Security
  Access --> Users
  Admin --> Security
  Almanax --> Common
  Almanax --> Items
  Almanax --> Notifications
  Almanax --> Security
  AndroidApps --> Common
  AndroidApps --> Security
  Api --> Application
  ApiKeys --> AppLogs
  ApiKeys --> Common
  ApiKeys --> Security
  AppLogs --> Security
  Application --> AppLogs
  Application --> Common
  Application --> Security
  Auth --> AppLogs
  Auth --> Common
  Auth --> Mail
  Auth --> Notifications
  Auth --> Security
  Auth --> Settings
  Breeding --> Security
  Breeds --> Common
  Breeds --> Security
  Catalog --> Security
  Catalogue --> Game
  Catalogue --> Items
  Catalogue --> Security
  Creatures --> Security
  Creatures --> Techniques
  Creatures --> Traits
  Creatures --> Types
  Feedback --> Security
  Game --> Security
  GameServers --> Common
  GameServers --> Notifications
  GameServers --> Realtime
  GameServers --> Security
  GameServers --> Users
  Huihuistore --> AndroidApps
  Huihuistore --> Security
  Infrastructure --> Common
  ItemTypes --> Security
  Items --> Common
  Items --> Game
  Items --> ItemTypes
  Items --> Security
  Jobs --> Common
  Jobs --> Security
  Llm --> Security
  Mail --> Security
  Notifications --> Realtime
  Notifications --> Security
  RoadToRiches --> Security
  ServerData --> Common
  ServerData --> Security
  Settings --> Security
  Sync --> Common
  Sync --> Game
  Sync --> Security
  Teams --> Common
  Teams --> Creatures
  Teams --> Security
  Teams --> Techniques
  Techniques --> Types
  TierList --> Common
  TierList --> Security
  Types --> Security
  Users --> Common
  Users --> Realtime
  Users --> Security
  Valorant --> Common
  Valorant --> Notifications
  Valorant --> Security
  Vpn --> Security
  WeightLogs --> Common
  WeightLogs --> Security
  Workshops --> Common
  Workshops --> Game
  Workshops --> Items
  Workshops --> Security
```
