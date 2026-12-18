<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useBourseStore } from '../store/bourse.store'
import AccountSummary from '../components/AccountSummary.vue'
import InstrumentsPanel from '../components/InstrumentsPanel.vue'
import ProjectionPanel from '../components/ProjectionPanel.vue'
import PlanPanel from '../components/PlanPanel.vue'
import CreateAccountModal from '../components/CreateAccountModal.vue'
import ImportModal from '../components/ImportModal.vue'
import BourseModal from '../components/BourseModal.vue'
import { formatDate } from '../utils/bourseFormat'
import toast from '@/services/toast'

type Tab = 'account' | 'instruments' | 'projection'

const store = useBourseStore()
const tab = ref<Tab>('account')
const showCreate = ref(false)
const showImport = ref(false)
const showDelete = ref(false)
const deleting = ref(false)

const tabs: { key: Tab; label: string; icon: string }[] = [
  { key: 'account', label: 'Compte', icon: 'mdi-wallet-outline' },
  { key: 'instruments', label: 'Instruments', icon: 'mdi-chart-line' },
  { key: 'projection', label: 'Prévision', icon: 'mdi-crystal-ball' },
]

onMounted(() => store.load().catch((e: any) => toast.error(e?.message ?? 'Chargement impossible')))

function onSelect(event: Event) {
  store.selectAccount(Number((event.target as HTMLSelectElement).value)).catch((e: any) => toast.error(e?.message ?? 'Chargement impossible'))
}

async function confirmDelete() {
  if (!store.selectedAccount) return
  deleting.value = true
  try {
    await store.deleteAccount(store.selectedAccount.id)
    toast.success('Compte supprimé')
    showDelete.value = false
  } catch (e: any) {
    toast.error(e?.message ?? 'Suppression impossible')
  } finally {
    deleting.value = false
  }
}
</script>

<template>
  <div class="bourse">
    <header class="bourse-header">
      <div class="tabs" role="tablist">
        <button
          v-for="t in tabs"
          :key="t.key"
          type="button"
          role="tab"
          :aria-selected="tab === t.key"
          :class="{ active: tab === t.key }"
          @click="tab = t.key"
        >
          <i :class="['mdi', t.icon]" aria-hidden="true" /> {{ t.label }}
        </button>
      </div>
    </header>

    <div v-if="store.loading && store.accounts.length === 0" aria-busy="true" class="loading">Chargement…</div>

    <template v-else-if="tab === 'account'">
      <div class="account-bar">
        <template v-if="store.accounts.length">
          <select :value="store.selectedAccountId ?? undefined" aria-label="Compte" @change="onSelect">
            <option v-for="a in store.accounts" :key="a.id" :value="a.id">{{ a.label }} · {{ a.kind }} · {{ a.broker }}</option>
          </select>
          <small v-if="store.selectedAccount">ouvert le {{ formatDate(store.selectedAccount.openedOn) }}</small>
        </template>
        <div class="spacer" />
        <button v-if="store.selectedAccount" type="button" @click="showImport = true">
          <i class="mdi mdi-upload" aria-hidden="true" /> Importer un relevé
        </button>
        <button type="button" class="secondary" @click="showCreate = true">
          <i class="mdi mdi-plus" aria-hidden="true" /> Compte
        </button>
        <button v-if="store.selectedAccount" type="button" class="icon" aria-label="Supprimer ce compte" title="Supprimer ce compte" @click="showDelete = true">
          <i class="mdi mdi-trash-can-outline" aria-hidden="true" />
        </button>
      </div>

      <p v-if="store.accounts.length === 0" class="empty">
        Crée ton compte (PEA ou compte-titres) puis importe le relevé d'opérations de ta banque.
      </p>
      <div v-else-if="store.summaryLoading && !store.summary" aria-busy="true" class="loading">Calcul…</div>
      <AccountSummary v-else-if="store.summary" :summary="store.summary" />
    </template>

    <InstrumentsPanel v-else-if="tab === 'instruments'" />
    <template v-else>
      <PlanPanel />
      <ProjectionPanel />
    </template>

    <CreateAccountModal v-if="showCreate" @close="showCreate = false" />
    <ImportModal v-if="showImport && store.selectedAccount" :account="store.selectedAccount" @close="showImport = false" />
    <BourseModal v-if="showDelete && store.selectedAccount" title="Supprimer le compte" :locked="deleting" @close="showDelete = false">
      <p>
        Supprimer <strong>{{ store.selectedAccount.label }}</strong> et toutes ses opérations importées ? Cette action est définitive.
      </p>
      <template #footer>
        <button type="button" class="secondary" :disabled="deleting" @click="showDelete = false">Annuler</button>
        <button type="button" class="danger" :aria-busy="deleting" :disabled="deleting" @click="confirmDelete">Supprimer</button>
      </template>
    </BourseModal>
  </div>
</template>

<style lang="scss" scoped>
.bourse {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  max-width: 1200px;
  width: 100%;
  margin: 0 auto;
}

.tabs {
  display: flex;
  gap: 0.25rem;
  border-bottom: 1px solid var(--pico-muted-border-color);

  button {
    margin: 0 0 -1px;
    width: auto;
    padding: 0.5rem 1rem;
    background: transparent;
    border: 0;
    border-bottom: 2px solid transparent;
    border-radius: 0;
    color: var(--pico-muted-color);
    font-size: 0.9rem;

    &:hover { color: inherit; }
    &.active { color: var(--pico-primary); border-bottom-color: var(--pico-primary); }
  }
}

.account-bar {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.5rem;

  select { margin: 0; width: auto; min-width: 16rem; height: 2.3rem; padding: 0 2rem 0 0.75rem; }
  small { width: auto; color: var(--pico-muted-color); font-size: 0.78rem; }
  .spacer { flex: 1; }
  button { margin: 0; width: auto; padding: 0.4rem 0.9rem; font-size: 0.875rem; }
  .icon { background: transparent; border: 0; color: var(--pico-muted-color); font-size: 1.15rem; padding: 0.3rem; &:hover { color: var(--pico-del-color); } }
}

.empty, .loading {
  color: var(--pico-muted-color);
  text-align: center;
  padding: 2rem 0;
}

.danger { background: var(--pico-del-color); border-color: var(--pico-del-color); color: #fff; }
</style>
