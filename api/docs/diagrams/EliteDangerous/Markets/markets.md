# EliteDangerous / Markets

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  IStationMarketRepository(["IStationMarketRepository"])
  MarketRecorder["MarketRecorder"]
  end
  subgraph Domain
  FleetCarrierMarket["FleetCarrierMarket"]
  MarketCommodity["MarketCommodity"]
  Station["Station"]
  StationMarket["StationMarket"]
  end
  subgraph Infrastructure
  EddnMarketHandler["EddnMarketHandler"]
  PostgresStationMarketRepository["PostgresStationMarketRepository"]
  end
  EddnMarketHandler --> MarketRecorder
  EddnMarketHandler --> MarketCommodity
  EddnMarketHandler --> Station
  EddnMarketHandler --> StationMarket
  IStationMarketRepository --> Station
  IStationMarketRepository --> StationMarket
  MarketRecorder --> IStationMarketRepository
  MarketRecorder --> FleetCarrierMarket
  MarketRecorder --> Station
  MarketRecorder --> StationMarket
  PostgresStationMarketRepository -.-> IStationMarketRepository
  PostgresStationMarketRepository --> Station
  PostgresStationMarketRepository --> StationMarket
  StationMarket --> MarketCommodity
```
