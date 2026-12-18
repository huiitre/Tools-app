//* Module Bourse, servi par l'API Core.
import { clientCore } from '@/services/axiosInstance'
import type {
  Account,
  AccountKind,
  AccountSummary,
  Broker,
  ImportPreview,
  ImportResult,
  Instrument,
  MonthlyContribution,
  Operation,
  PlanProjection,
  PlanRequest,
  Projection,
  SavingsProduct,
} from '../types/bourse.types'

const BASE = '/bourse'

const fileForm = (file: File) => {
  const form = new FormData()
  form.append('File', file)
  return form
}

const multipart = { headers: { 'Content-Type': 'multipart/form-data' } }

export const fetchBrokers = async () => (await clientCore.get<Broker[]>(`${BASE}/brokers`)).data

export const fetchAccounts = async () => (await clientCore.get<Account[]>(`${BASE}/accounts`)).data

export const createAccount = async (account: { broker: string; kind: AccountKind; label: string; openedOn: string }) =>
  (await clientCore.post<Account>(`${BASE}/accounts`, account)).data

export const deleteAccount = (accountId: number) => clientCore.delete(`${BASE}/accounts/${accountId}`)

export const fetchSummary = async (accountId: number) =>
  (await clientCore.get<AccountSummary>(`${BASE}/accounts/${accountId}/summary`)).data

export const fetchOperations = async (accountId: number) =>
  (await clientCore.get<Operation[]>(`${BASE}/accounts/${accountId}/operations`)).data

export const previewImport = async (accountId: number, file: File) =>
  (await clientCore.post<ImportPreview>(`${BASE}/accounts/${accountId}/imports/preview`, fileForm(file), multipart)).data

export const importStatement = async (accountId: number, file: File) =>
  (await clientCore.post<ImportResult>(`${BASE}/accounts/${accountId}/imports`, fileForm(file), multipart)).data

export const mapLabel = async (broker: string, label: string, isin: string) =>
  (await clientCore.put<Instrument>(`${BASE}/label-mappings`, { broker, label, isin })).data

export const fetchInstruments = async () => (await clientCore.get<Instrument[]>(`${BASE}/instruments`)).data

export const followInstrument = async (isin: string) =>
  (await clientCore.post<Instrument>(`${BASE}/instruments`, { isin })).data

export const unfollowInstrument = (instrumentId: number) => clientCore.delete(`${BASE}/instruments/${instrumentId}`)

export const fetchSavings = async () => (await clientCore.get<SavingsProduct[]>(`${BASE}/savings`)).data

export const project = async (allocations: { instrumentId: number; amount: number }[]) =>
  (await clientCore.post<Projection>(`${BASE}/projection`, { allocations })).data

export const fetchContributions = async () => (await clientCore.get<MonthlyContribution[]>(`${BASE}/contributions`)).data

export const saveContributions = async (contributions: { instrumentId: number; monthlyAmount: number }[]) =>
  (await clientCore.put<MonthlyContribution[]>(`${BASE}/contributions`, { contributions })).data

export const projectPlan = async (request: PlanRequest) =>
  (await clientCore.post<PlanProjection>(`${BASE}/projection/plan`, request)).data
