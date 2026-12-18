// Contrats de l'API Bourse (`api/Modules/Bourse`). Dates au format AAAA-MM-JJ, montants en euros.

export interface Broker {
  code: string
  name: string
}

export type AccountKind = 'PEA' | 'CTO'

export interface Account {
  id: number
  broker: string
  kind: AccountKind
  label: string
  openedOn: string
}

export interface Instrument {
  id: number
  isin: string
  ticker: string
  name: string
  currency: string
  lastClose: number | null
  lastCloseDate: string | null
  historyFrom: string | null
}

export interface InstrumentRef {
  id: number
  isin: string
  name: string
}

export interface Performance {
  invested: number
  proceeds: number
  fees: number
  value: number | null
  gain: number | null
  gainRate: number | null
  annualizedReturn: number | null
}

export interface Holding {
  instrument: InstrumentRef
  quantity: number
  lastClose: number | null
  lastCloseDate: string | null
  performance: Performance
}

export interface Lot {
  operationId: number
  instrument: InstrumentRef
  date: string
  quantity: number
  price: number
  performance: Performance
}

export interface SavingsComparison {
  code: string
  name: string
  currentRate: number
  performance: Performance
}

export interface InstrumentComparison {
  instrument: InstrumentRef
  historyFrom: string | null
  performance: Performance | null
}

export interface Tax {
  fiveYearsOn: string
  fiveYearsReached: boolean
  taxNow: number
  netIfSoldNow: number
  taxAfterFiveYears: number
  netIfSoldAfterFiveYears: number
}

export type ChartSeriesKind = 'invested' | 'portfolio' | 'savings' | 'instrument' | 'projection'

export interface ChartSeries {
  key: string
  label: string
  kind: ChartSeriesKind
  values: (number | null)[]
}

export interface Chart {
  dates: string[]
  series: ChartSeries[]
}

export interface AccountSummary {
  account: Account
  asOf: string
  total: Performance
  holdings: Holding[]
  lots: Lot[]
  savings: SavingsComparison[]
  alternatives: InstrumentComparison[]
  tax: Tax | null
  chart: Chart
}

export interface Operation {
  id: number
  instrumentId: number
  instrumentName: string
  type: 'BUY' | 'SELL'
  date: string
  quantity: number
  price: number
  grossAmount: number
  fees: number
  netAmount: number
}

export interface StatementLabel {
  label: string
  lines: number
  instrumentId: number | null
  instrumentName: string | null
  isin: string | null
}

export interface ImportPreview {
  periodFrom: string
  periodTo: string
  linesRead: number
  linesToAdd: number
  linesAlreadyImported: number
  labels: StatementLabel[]
}

export interface ImportResult {
  id: number
  importedAt: string
  periodFrom: string
  periodTo: string
  linesRead: number
  linesAdded: number
}

export interface SavingsProduct {
  code: string
  name: string
  currentRate: number
  rates: { effectiveFrom: string; rate: number }[]
}

export interface ProjectionScenario {
  years: number
  pessimistic: number
  median: number
  optimistic: number
}

export interface InstrumentProjection {
  instrument: InstrumentRef
  amount: number
  historyFrom: string | null
  historyYears: number | null
  reliable: boolean
  medianAnnualReturn: number | null
  annualVolatility: number | null
  scenarios: ProjectionScenario[]
}

export interface Projection {
  totalAmount: number
  horizons: number[]
  instruments: InstrumentProjection[]
  savings: { code: string; name: string; currentRate: number; scenarios: ProjectionScenario[] }[]
}

export interface MonthlyContribution {
  instrument: InstrumentRef
  monthlyAmount: number
}

export interface PlanInstrument {
  instrument: InstrumentRef
  initial: number
  monthly: number
  lastClose: number | null
  historyFrom: string | null
  historyYears: number | null
  reliable: boolean
  medianAnnualReturn: number | null
  annualVolatility: number | null
  medians: number[]
}

export interface PlanScenario {
  years: number
  invested: number
  pessimistic: number
  median: number
  optimistic: number
}

export interface PlanProjection {
  initial: number
  monthly: number
  instruments: PlanInstrument[]
  scenarios: PlanScenario[]
  savings: { code: string; name: string; currentRate: number; values: number[] }[]
  chart: Chart
}

export interface PlanRequest {
  accountId: number | null
  initial: { instrumentId: number; amount: number }[]
  monthly: { instrumentId: number; monthlyAmount: number }[]
}
