<script setup lang="ts">
import { computed, onMounted, onUnmounted } from 'vue'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import SystemNameField from '@/modules/EliteDangerous/search/components/SystemNameField.vue'
import ContactList from './components/ContactList.vue'
import RareGoodsList from './components/RareGoodsList.vue'
import PowerplaySystemRow from './components/PowerplaySystemRow.vue'
import { usePledgeStore } from './store/pledge.store'
import { usePowerplaySearchStore } from './store/powerplaySearch.store'
import { usePowerplaySystemsStore } from './store/powerplaySystems.store'
import type { StationOffer, StationPlace } from './types/powerplay.types'
import { CONTROLLED_STATES, OBJECTIVES, originRefusal, POWERS } from './utils/powerplayLabels'
import { TASK_GROUPS } from './utils/powerplayTasks'

// Sous-onglet « Powerplay » de la page Recherche : les systèmes les plus proches où agir pour une Puissance.
const store = usePowerplaySearchStore()
const shared = usePowerplaySystemsStore()
const navigation = useNavigationStore()
const pledge = usePledgeStore()

const objectives = computed(() => OBJECTIVES.filter(objective => store.task === null || store.task.objectives.includes(objective.code)))
const isImposed = computed(() => (store.imposed?.trim() ?? '') !== '')
const verified = computed(() => store.task?.verifiedFor?.includes(store.choice.objective) ?? false)
const onTaskChange = (event: Event) => store.chooseTask((event.target as HTMLSelectElement).value || null)

const NO_OFFERS: StationOffer[] = []
const NO_PLACES: StationPlace[] = []
const offersBySystem = computed(() => {
  const bySystem = new Map<number, StationOffer[]>()
  if (store.searchedTask?.market !== 'CHEAP_GOODS') return bySystem
  for (const offer of store.offers ?? []) bySystem.set(offer.systemAddress, [...bySystem.get(offer.systemAddress) ?? [], offer])
  return bySystem
})

// Étapes de la tâche, numérotées dans l'ordre où les faire.
const buysRareGoods = computed(() => store.searchedTask?.market === 'RARE_GOODS')
const startsAtContact = computed(() => store.searchedContact?.when === 'BEFORE')
const endsAtContact = computed(() => store.searchedContact?.when === 'AFTER')
const mainStep = computed(() => (buysRareGoods.value || startsAtContact.value ? 2 : 1))

async function search() {
  try {
    await store.search()
  } catch (error) {
    toast.error(errorMessage(error, 'Erreur lors de la recherche'))
  }
}

onMounted(shared.follow)
onUnmounted(shared.unfollow)
</script>

<template>
  <div class="page">
    <form class="card" @submit.prevent="search">
      <div class="fields">
        <label>
          Puissance
          <select v-model="store.power" required>
            <option value="" disabled>Choisir</option>
            <option v-for="power in POWERS" :key="power" :value="power">{{ power }}{{ power === pledge.power ? ' (la tienne)' : '' }}</option>
          </select>
        </label>
        <label>
          Départ
          <SystemNameField v-model="store.origin" :placeholder="navigation.currentSystem?.name ?? 'Nom du système'" />
          <small v-if="navigation.currentSystem">Vide : ta position</small>
        </label>
        <label>
          Système imposé
          <SystemNameField v-model="store.imposed" placeholder="Aucun" />
          <small>Si ta mission nomme un système</small>
        </label>
        <label>
          Que veux-tu faire ?
          <select :value="store.choice.task ?? ''" @change="onTaskChange">
            <option value="">Peu importe</option>
            <optgroup v-for="group in TASK_GROUPS" :key="group.label" :label="group.label">
              <option v-for="task in group.tasks" :key="task.code" :value="task.code">{{ task.label }}</option>
            </optgroup>
          </select>
        </label>
      </div>

      <p v-if="store.task" class="muted">
        {{ store.task.hint }}
        <span v-if="!store.task.inGame">Nom non vérifié dans le jeu.</span>
        <template v-if="!isImposed">
          <span v-if="verified" class="ready">Vérifié en jeu.</span>
          <span v-else-if="store.task.confirmed">Règle de joueurs, pas encore vérifiée en jeu.</span>
          <span v-else class="lacking">Type de système non confirmé : choisis l'objectif.</span>
        </template>
      </p>

      <div v-if="!isImposed" class="options" role="toolbar" aria-label="Objectif">
        <button
          v-for="objective in objectives"
          :key="objective.code"
          type="button"
          class="option"
          :class="{ active: store.choice.objective === objective.code }"
          :aria-pressed="store.choice.objective === objective.code"
          :title="objective.hint"
          @click="store.choice.objective = objective.code"
        >{{ objective.label }}</button>
      </div>

      <div v-if="!isImposed && store.choice.objective !== 'ACQUISITION'" class="options" role="toolbar" aria-label="État du système">
        <button
          v-for="state in CONTROLLED_STATES"
          :key="state.code"
          type="button"
          class="option"
          :class="{ active: store.choice.states.includes(state.code) }"
          :aria-pressed="store.choice.states.includes(state.code)"
          :title="state.english"
          @click="store.toggleState(state.code)"
        >{{ state.label }}</button>
        <small class="muted">Aucun choisi : tous</small>
      </div>

      <button type="submit" class="submit" :aria-busy="store.searching" :disabled="store.searching || !store.canSearch">Chercher</button>
    </form>

    <p v-if="store.originCheck" class="card verdict" role="status">
      <span v-if="store.originCheck.verdict === 'Suitable'" class="ready">{{ store.originName }}, ton départ, convient : il est en tête de liste.</span>
      <span v-else class="lacking">{{ store.originName }}, ton départ, ne convient pas : {{ originRefusal(store.originCheck, store.searchedService) }}. Voici les plus proches qui conviennent.</span>
    </p>

    <RareGoodsList v-if="store.searchedFrom && buysRareGoods && store.offers" class="card" title="1. Acheter les marchandises rares" :offers="store.offers" :from="store.searchedFrom" />

    <ContactList
      v-if="startsAtContact && store.searchedContact && store.contacts"
      class="card"
      :title="`1. ${store.searchedContact.label}`"
      :systems="store.contacts"
      :places="store.places"
      :power="store.searchedPower"
    />

    <section v-if="store.searchedFrom" class="card">
      <h3 v-if="store.searchedTask">{{ mainStep }}. {{ store.searchedTask.action }}</h3>
      <ol v-if="store.searchedTask?.details" class="muted">
        <li v-for="detail in store.searchedTask.details" :key="detail">{{ detail }}</li>
      </ol>
      <p v-if="store.searchedTask?.warning" class="muted"><span class="lacking">{{ store.searchedTask.warning }}</span></p>
      <p v-if="store.found.length === 0" class="muted">Aucun système connu pour ces critères.</p>
      <ul v-else :class="{ bounded: endsAtContact }">
        <PowerplaySystemRow
          v-for="item in store.found"
          :key="item.system.systemAddress"
          :system="item.system"
          :distance="item.distance"
          :power="store.searchedPower"
          :offers="offersBySystem.get(item.system.systemAddress) ?? NO_OFFERS"
          :places="store.places.get(item.system.systemAddress) ?? NO_PLACES"
        />
      </ul>
    </section>

    <ContactList
      v-if="endsAtContact && store.searchedContact && store.contacts"
      class="card"
      :title="`${mainStep + 1}. ${store.searchedContact.label}`"
      :systems="store.contacts"
      :places="store.places"
      :power="store.searchedPower"
    />
  </div>
</template>

<style lang="scss" scoped>
@use '../engineering/components/engineering.scss';

.page { display: grid; grid-template-columns: minmax(0, 1fr); gap: 0.75rem; }

.card {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 0.75rem;
  min-width: 0;
  margin: 0;
  padding: 0.9rem 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
}

.fields { display: grid; grid-template-columns: repeat(auto-fit, minmax(13rem, 1fr)); gap: 0.6rem; max-width: 72rem; }

.fields label {
  margin: 0;
  color: var(--pico-muted-color);
  font-size: 0.75rem;

  > small { display: block; margin-top: 0.15rem; font-size: 0.7rem; }
}

select { height: 2rem; margin: 0.25rem 0 0; padding: 0 2rem 0 0.6rem; font-size: 0.8rem; }
.options { align-items: center; }
.submit { justify-self: start; width: auto; margin: 0; padding: 0.4rem 1rem; font-size: 0.82rem; }
.muted { margin: 0; color: var(--pico-muted-color); font-size: 0.78rem; line-height: 1.5; }

h3 { margin: 0; font-size: 0.85rem; }
.verdict { font-size: 0.82rem; line-height: 1.4; }
ol { padding-left: 1.2rem; list-style: decimal; }
ol li { margin: 0; font-size: inherit; }
ul { margin: 0; padding: 0; }
// La dernière étape reste visible sous la liste.
.bounded { max-height: 24rem; overflow-y: auto; }
ul > :deep(:first-child) { border-top: none; }
</style>
