# Dépendances entre sous-modules

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  Access["Access<br/>23 types"]
  Accounts["Accounts<br/>22 types"]
  Admin["Admin<br/>7 types"]
  Almanax["Almanax<br/>15 types"]
  Analysis["Analysis<br/>37 types"]
  AndroidApps["AndroidApps<br/>37 types"]
  Api["Api<br/>2 types"]
  ApiKeys["ApiKeys<br/>15 types"]
  AppLogs["AppLogs<br/>21 types"]
  Application["Application<br/>28 types"]
  Auth["Auth<br/>71 types"]
  Breeding["Breeding<br/>26 types"]
  Breeds["Breeds<br/>7 types"]
  Catalog["Catalog<br/>26 types"]
  Catalogue["Catalogue<br/>11 types"]
  Commanders["Commanders<br/>20 types"]
  Common["Common<br/>33 types"]
  Conflicts["Conflicts<br/>6 types"]
  Contributions["Contributions<br/>9 types"]
  Creatures["Creatures<br/>10 types"]
  Domain["Domain<br/>5 types"]
  Eddn["Eddn<br/>14 types"]
  Engineering["Engineering<br/>77 types"]
  Exobiology["Exobiology<br/>23 types"]
  Extraction["Extraction<br/>27 types"]
  Extractors["Extractors<br/>21 types"]
  Feedback["Feedback<br/>12 types"]
  FleetCarriers["FleetCarriers<br/>52 types"]
  FrenchNames["FrenchNames<br/>8 types"]
  Galaxy["Galaxy<br/>22 types"]
  Game["Game<br/>7 types"]
  GameServers["GameServers<br/>82 types"]
  Health["Health<br/>5 types"]
  Huihuistore["Huihuistore<br/>10 types"]
  Imports["Imports<br/>24 types"]
  Infrastructure["Infrastructure<br/>4 types"]
  Instruments["Instruments<br/>20 types"]
  ItemTypes["ItemTypes<br/>5 types"]
  Items["Items<br/>23 types"]
  Itineraries["Itineraries<br/>29 types"]
  Jobs["Jobs<br/>5 types"]
  Llm["Llm<br/>8 types"]
  Mail["Mail<br/>18 types"]
  Markets["Markets<br/>19 types"]
  Meals["Meals<br/>14 types"]
  MessageStreams["MessageStreams<br/>4 types"]
  Notifications["Notifications<br/>17 types"]
  Outfitting["Outfitting<br/>64 types"]
  Powerplay["Powerplay<br/>22 types"]
  Realtime["Realtime<br/>13 types"]
  Savings["Savings<br/>11 types"]
  Searches["Searches<br/>48 types"]
  Security["Security<br/>27 types"]
  ServerData["ServerData<br/>30 types"]
  Settings["Settings<br/>24 types"]
  SpanshImports["SpanshImports<br/>29 types"]
  Sync["Sync<br/>142 types"]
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
  Accounts --> Analysis
  Accounts --> Common
  Accounts --> Imports
  Accounts --> Instruments
  Accounts --> Security
  Admin --> Security
  Almanax --> Common
  Almanax --> Items
  Almanax --> Notifications
  Almanax --> Security
  Analysis --> Accounts
  Analysis --> Contributions
  Analysis --> Instruments
  Analysis --> Savings
  Analysis --> Security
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
  Commanders --> Security
  Contributions --> Analysis
  Contributions --> Common
  Contributions --> Instruments
  Contributions --> Security
  Creatures --> Security
  Creatures --> Techniques
  Creatures --> Traits
  Creatures --> Types
  Eddn --> MessageStreams
  Eddn --> Security
  Engineering --> Commanders
  Engineering --> Common
  Engineering --> Security
  Exobiology --> Security
  Extraction --> Extractors
  Extractors --> Access
  Extractors --> Common
  Extractors --> Mail
  Extractors --> Notifications
  Extractors --> Security
  Feedback --> Security
  FleetCarriers --> Notifications
  FleetCarriers --> Security
  FleetCarriers --> Settings
  FrenchNames --> Security
  Galaxy --> Security
  Game --> Security
  GameServers --> Common
  GameServers --> Notifications
  GameServers --> Realtime
  GameServers --> Security
  GameServers --> Users
  Huihuistore --> AndroidApps
  Huihuistore --> Security
  Imports --> Accounts
  Imports --> Common
  Imports --> Instruments
  Imports --> Security
  Infrastructure --> Common
  Instruments --> Common
  Instruments --> Contributions
  Instruments --> Security
  ItemTypes --> Security
  Items --> Common
  Items --> Game
  Items --> ItemTypes
  Items --> Security
  Itineraries --> Security
  Jobs --> Common
  Jobs --> Security
  Llm --> Security
  Mail --> Security
  Markets --> Security
  Meals --> Common
  Meals --> Security
  Notifications --> Realtime
  Notifications --> Security
  Outfitting --> Commanders
  Outfitting --> Common
  Outfitting --> Engineering
  Outfitting --> Security
  Powerplay --> Engineering
  Powerplay --> Security
  Powerplay --> Settings
  Realtime --> Security
  Savings --> Common
  Savings --> Security
  Searches --> Itineraries
  Searches --> Outfitting
  Searches --> Security
  ServerData --> Common
  ServerData --> Security
  Settings --> Security
  SpanshImports --> Markets
  SpanshImports --> Powerplay
  SpanshImports --> Security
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
