# Bourse / Instruments

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BourseInstrumentsController["BourseInstrumentsController"]
  end
  subgraph Application
  FollowInstrumentUseCase["FollowInstrumentUseCase"]
  IInstrumentPriceRepository(["IInstrumentPriceRepository"])
  IInstrumentRepository(["IInstrumentRepository"])
  IMarketDataProvider(["IMarketDataProvider"])
  InstrumentPriceSynchronizer["InstrumentPriceSynchronizer"]
  InstrumentRegistry["InstrumentRegistry"]
  InstrumentView["InstrumentView"]
  ListMyInstrumentsUseCase["ListMyInstrumentsUseCase"]
  MarketInstrument["MarketInstrument"]
  PriceRange["PriceRange"]
  UnfollowInstrumentUseCase["UnfollowInstrumentUseCase"]
  end
  subgraph Domain
  DailyPrice["DailyPrice"]
  Instrument["Instrument"]
  Isin["Isin"]
  end
  subgraph Infrastructure
  InstrumentPriceSchedulerService["InstrumentPriceSchedulerService"]
  PostgresInstrumentPriceRepository["PostgresInstrumentPriceRepository"]
  PostgresInstrumentRepository["PostgresInstrumentRepository"]
  YahooFinanceOptions["YahooFinanceOptions"]
  YahooFinanceProvider["YahooFinanceProvider"]
  end
  BourseInstrumentsController --> FollowInstrumentUseCase
  BourseInstrumentsController --> ListMyInstrumentsUseCase
  BourseInstrumentsController --> UnfollowInstrumentUseCase
  BourseInstrumentsController --> Isin
  FollowInstrumentUseCase --> IInstrumentPriceRepository
  FollowInstrumentUseCase --> IInstrumentRepository
  FollowInstrumentUseCase --> InstrumentPriceSynchronizer
  FollowInstrumentUseCase --> InstrumentRegistry
  IInstrumentPriceRepository --> DailyPrice
  IInstrumentRepository --> Instrument
  IMarketDataProvider --> DailyPrice
  Instrument --> Isin
  InstrumentPriceSynchronizer --> IInstrumentPriceRepository
  InstrumentPriceSynchronizer --> IInstrumentRepository
  InstrumentPriceSynchronizer --> IMarketDataProvider
  InstrumentPriceSynchronizer --> Instrument
  InstrumentRegistry --> IInstrumentRepository
  InstrumentRegistry --> IMarketDataProvider
  InstrumentRegistry --> Instrument
  InstrumentRegistry --> Isin
  InstrumentView --> Instrument
  InstrumentView --> Isin
  ListMyInstrumentsUseCase --> IInstrumentPriceRepository
  ListMyInstrumentsUseCase --> IInstrumentRepository
  PostgresInstrumentPriceRepository -.-> IInstrumentPriceRepository
  PostgresInstrumentPriceRepository --> DailyPrice
  PostgresInstrumentRepository -.-> IInstrumentRepository
  PostgresInstrumentRepository --> Instrument
  PostgresInstrumentRepository --> Isin
  UnfollowInstrumentUseCase --> IInstrumentRepository
  YahooFinanceProvider -.-> IMarketDataProvider
  YahooFinanceProvider --> DailyPrice
```
