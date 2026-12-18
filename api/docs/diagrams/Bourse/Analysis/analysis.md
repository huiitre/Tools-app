# Bourse / Analysis

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BourseProjectionController["BourseProjectionController"]
  end
  subgraph Application
  AccountSummaryView["AccountSummaryView"]
  ChartSeriesView["ChartSeriesView"]
  ChartView["ChartView"]
  GetAccountSummaryUseCase["GetAccountSummaryUseCase"]
  HoldingView["HoldingView"]
  InstrumentComparisonView["InstrumentComparisonView"]
  InstrumentProjectionView["InstrumentProjectionView"]
  InstrumentRefView["InstrumentRefView"]
  LotView["LotView"]
  PerformanceView["PerformanceView"]
  PlanInstrumentView["PlanInstrumentView"]
  PlanProjectionView["PlanProjectionView"]
  PlanSavingsView["PlanSavingsView"]
  PlanScenarioView["PlanScenarioView"]
  ProjectInvestmentUseCase["ProjectInvestmentUseCase"]
  ProjectionAllocation["ProjectionAllocation"]
  ProjectionScenarioView["ProjectionScenarioView"]
  ProjectionView["ProjectionView"]
  SavingsComparisonView["SavingsComparisonView"]
  SavingsProjectionView["SavingsProjectionView"]
  SimulatePlanCommand["SimulatePlanCommand"]
  SimulatePlanUseCase["SimulatePlanUseCase"]
  TaxView["TaxView"]
  end
  subgraph Domain
  HoldingValuation["HoldingValuation"]
  LotValuation["LotValuation"]
  PeaTaxation["PeaTaxation"]
  Performance["Performance"]
  PlanLine["PlanLine"]
  PlanPoint["PlanPoint"]
  PlanSimulator["PlanSimulator"]
  PortfolioValuation["PortfolioValuation"]
  PriceHistory["PriceHistory"]
  ProjectionModel["ProjectionModel"]
  ProjectionScenario["ProjectionScenario"]
  TaxEstimate["TaxEstimate"]
  Xirr["Xirr"]
  end
  AccountSummaryView --> ChartView
  AccountSummaryView --> PerformanceView
  BourseProjectionController --> ProjectInvestmentUseCase
  BourseProjectionController --> SimulatePlanUseCase
  GetAccountSummaryUseCase --> HoldingValuation
  GetAccountSummaryUseCase --> PeaTaxation
  GetAccountSummaryUseCase --> Performance
  GetAccountSummaryUseCase --> PortfolioValuation
  GetAccountSummaryUseCase --> PriceHistory
  HoldingValuation --> Performance
  HoldingView --> InstrumentRefView
  HoldingView --> PerformanceView
  HoldingView --> Performance
  InstrumentComparisonView --> InstrumentRefView
  InstrumentComparisonView --> Performance
  InstrumentProjectionView --> InstrumentRefView
  LotValuation --> Performance
  LotView --> InstrumentRefView
  LotView --> PerformanceView
  LotView --> Performance
  PeaTaxation --> TaxEstimate
  PerformanceView --> Performance
  PlanInstrumentView --> InstrumentRefView
  PlanLine --> ProjectionModel
  PlanProjectionView --> ChartView
  PlanSimulator --> PlanLine
  PlanSimulator --> PlanPoint
  PortfolioValuation --> HoldingValuation
  PortfolioValuation --> LotValuation
  PortfolioValuation --> Performance
  PortfolioValuation --> PriceHistory
  PortfolioValuation --> Xirr
  ProjectInvestmentUseCase --> ProjectionModel
  ProjectionModel --> ProjectionScenario
  SavingsComparisonView --> PerformanceView
  SavingsComparisonView --> Performance
  SimulatePlanCommand --> ProjectionAllocation
  SimulatePlanUseCase --> PlanLine
  SimulatePlanUseCase --> PlanPoint
  SimulatePlanUseCase --> PlanSimulator
  SimulatePlanUseCase --> ProjectionModel
  TaxView --> TaxEstimate
```
