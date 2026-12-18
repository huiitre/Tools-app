import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import * as bourseFetch from '../fetch/bourse.fetch'
import type { Account, AccountKind, AccountSummary, Broker, Instrument, SavingsProduct } from '../types/bourse.types'

// Dernier compte ouvert : confort propre à ce navigateur.
const SELECTED_KEY = 'bourse.selectedAccount'

export const useBourseStore = defineStore('bourse', () => {
  const brokers = ref<Broker[]>([])
  const accounts = ref<Account[]>([])
  const instruments = ref<Instrument[]>([])
  const savings = ref<SavingsProduct[]>([])
  const selectedAccountId = ref<number | null>(Number(localStorage.getItem(SELECTED_KEY)) || null)
  const summary = ref<AccountSummary | null>(null)
  const loading = ref(false)
  const summaryLoading = ref(false)

  const selectedAccount = computed(() => accounts.value.find(a => a.id === selectedAccountId.value) ?? null)

  async function load() {
    loading.value = true
    try {
      ;[brokers.value, accounts.value, instruments.value, savings.value] = await Promise.all([
        bourseFetch.fetchBrokers(),
        bourseFetch.fetchAccounts(),
        bourseFetch.fetchInstruments(),
        bourseFetch.fetchSavings(),
      ])
      if (!selectedAccount.value) selectedAccountId.value = accounts.value[0]?.id ?? null
      await loadSummary()
    } finally {
      loading.value = false
    }
  }

  async function selectAccount(accountId: number) {
    selectedAccountId.value = accountId
    localStorage.setItem(SELECTED_KEY, String(accountId))
    await loadSummary()
  }

  async function loadSummary() {
    const accountId = selectedAccountId.value
    if (accountId === null) {
      summary.value = null
      return
    }
    summaryLoading.value = true
    try {
      const loaded = await bourseFetch.fetchSummary(accountId)
      // Un autre compte a pu être choisi pendant le chargement.
      if (selectedAccountId.value === accountId) summary.value = loaded
    } finally {
      summaryLoading.value = false
    }
  }

  async function createAccount(account: { broker: string; kind: AccountKind; label: string; openedOn: string }) {
    const created = await bourseFetch.createAccount(account)
    accounts.value = [...accounts.value, created].sort((a, b) => a.label.localeCompare(b.label))
    await selectAccount(created.id)
  }

  async function deleteAccount(accountId: number) {
    await bourseFetch.deleteAccount(accountId)
    accounts.value = accounts.value.filter(a => a.id !== accountId)
    if (selectedAccountId.value === accountId) {
      selectedAccountId.value = accounts.value[0]?.id ?? null
      localStorage.removeItem(SELECTED_KEY)
      await loadSummary()
    }
  }

  async function reloadInstruments() {
    instruments.value = await bourseFetch.fetchInstruments()
  }

  async function followInstrument(isin: string) {
    const instrument = await bourseFetch.followInstrument(isin)
    await reloadInstruments()
    await loadSummary()
    return instrument
  }

  async function unfollowInstrument(instrumentId: number) {
    await bourseFetch.unfollowInstrument(instrumentId)
    instruments.value = instruments.value.filter(i => i.id !== instrumentId)
    await loadSummary()
  }

  // Données personnelles : le compte suivant ne doit jamais voir celles du précédent.
  function clearAll() {
    brokers.value = []
    accounts.value = []
    instruments.value = []
    savings.value = []
    summary.value = null
    selectedAccountId.value = null
  }

  return {
    brokers,
    accounts,
    instruments,
    savings,
    selectedAccountId,
    selectedAccount,
    summary,
    loading,
    summaryLoading,
    load,
    selectAccount,
    loadSummary,
    createAccount,
    deleteAccount,
    reloadInstruments,
    followInstrument,
    unfollowInstrument,
    clearAll,
  }
})
