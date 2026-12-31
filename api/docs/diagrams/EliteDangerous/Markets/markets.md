# EliteDangerous / Markets

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  MarketsController["MarketsController"]
  end
  subgraph Application
  IStationMarketRepository(["IStationMarketRepository"])
  IStationOfferRepository(["IStationOfferRepository"])
  ListCheapGoodsBuyersUseCase["ListCheapGoodsBuyersUseCase"]
  ListRareGoodsUseCase["ListRareGoodsUseCase"]
  ListServiceStationsUseCase["ListServiceStationsUseCase"]
  MarketRecorder["MarketRecorder"]
  end
  subgraph Domain
  FleetCarrierMarket["FleetCarrierMarket"]
  GroundStation["GroundStation"]
  MarketCommodity["MarketCommodity"]
  Station["Station"]
  StationMarket["StationMarket"]
  StationOffer["StationOffer"]
  StationPlace["StationPlace"]
  StationService["StationService"]
  end
  subgraph Infrastructure
  EddnMarketHandler["EddnMarketHandler"]
  PostgresStationMarketRepository["PostgresStationMarketRepository"]
  PostgresStationOfferRepository["PostgresStationOfferRepository"]
  UsableStation["UsableStation"]
  end
  EddnMarketHandler --> MarketRecorder
  EddnMarketHandler --> MarketCommodity
  EddnMarketHandler --> Station
  EddnMarketHandler --> StationMarket
  IStationMarketRepository --> Station
  IStationMarketRepository --> StationMarket
  IStationOfferRepository --> StationOffer
  IStationOfferRepository --> StationPlace
  ListCheapGoodsBuyersUseCase --> IStationOfferRepository
  ListCheapGoodsBuyersUseCase --> StationOffer
  ListRareGoodsUseCase --> IStationOfferRepository
  ListRareGoodsUseCase --> StationOffer
  ListServiceStationsUseCase --> IStationOfferRepository
  ListServiceStationsUseCase --> StationPlace
  MarketRecorder --> IStationMarketRepository
  MarketRecorder --> FleetCarrierMarket
  MarketRecorder --> Station
  MarketRecorder --> StationMarket
  MarketsController --> ListCheapGoodsBuyersUseCase
  MarketsController --> ListRareGoodsUseCase
  MarketsController --> ListServiceStationsUseCase
  MarketsController --> StationOffer
  MarketsController --> StationPlace
  PostgresStationMarketRepository -.-> IStationMarketRepository
  PostgresStationMarketRepository --> Station
  PostgresStationMarketRepository --> StationMarket
  PostgresStationOfferRepository -.-> IStationOfferRepository
  PostgresStationOfferRepository --> GroundStation
  PostgresStationOfferRepository --> StationOffer
  PostgresStationOfferRepository --> StationPlace
  Station --> StationService
  StationMarket --> MarketCommodity
  StationOffer --> GroundStation
  StationPlace --> GroundStation
```
