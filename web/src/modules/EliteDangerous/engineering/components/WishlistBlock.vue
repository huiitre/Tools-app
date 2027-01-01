<script setup lang="ts">
import { ref } from 'vue'
import toast from '@/services/toast'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import type { CraftWish, EngineerCard, LineEngineer, ShoppingCraft, ShoppingLine, ShoppingList, WishlistLine } from '../types/engineering.types'
import { craftGradeLabel, craftGroup, craftName, improvementLabel, lineEngineerLabel, lineLabel, slotLabel } from '../utils/engineeringLabels'
import { lineShipLabel } from '../utils/shipBuild'
import { errorMessage } from '@/services/errorMessage'
import CopySystemButton from './CopySystemButton.vue'
import ReadinessLabel from './ReadinessLabel.vue'

// shopping et cards : ce qui est prêt, ingénieurs de chaque ligne et leur système, seulement dans la liste de courses.
const props = defineProps<{ lines: WishlistLine[]; crafts: CraftWish[]; canEdit: boolean; shopping?: ShoppingList | null; cards?: EngineerCard[] }>()
const emit = defineEmits<{ edit: [line: WishlistLine] }>()

const store = useEngineeringPlanStore()
const removing = ref<number | string | null>(null)

const fleet = useFleetStore()
const shipBuilds = useShipBuildsStore()
const shipLabel = (line: WishlistLine) => lineShipLabel(line, fleet.ships, shipBuilds.builds)

// Essais de l'onglet ouvert dans la liste de courses, sinon ceux du projet de la ligne.
const rollsOf = (line: WishlistLine) => shoppingOf(line)?.rolls ?? line.rolls

const wantedGrades = (line: WishlistLine) =>
  rollsOf(line).map((rolls, index) => ({ grade: index + 1, rolls })).filter(entry => entry.rolls > 0)

const shoppingOf = (line: WishlistLine) => props.shopping?.lines.find(entry => entry.lineId === line.id) ?? null

const craftId = (craft: CraftWish | ShoppingCraft) => `${craft.kind}-${craft.target}-${craft.name}-${craft.grade}`
const shoppingOfCraft = (craft: CraftWish) => props.shopping?.crafts.find(entry => craftId(entry) === craftId(craft)) ?? null

const systemOf = (engineer: LineEngineer) => props.cards?.find(card => card.name === engineer.name)?.system ?? null

// Les ingénieurs prêts suffisent ; sans aucun, tous, avec ce qui manque à chacun.
function shownEngineers(entry: ShoppingLine | ShoppingCraft): LineEngineer[] {
  const ready = entry.engineers.filter(engineer => engineer.ready)
  return ready.length > 0 ? ready : entry.engineers
}

async function removeCraft(craft: CraftWish) {
  removing.value = craftId(craft)
  try {
    await store.saveCraftWish(craft.commanderFid, craft, 0)
  } catch (error) {
    toast.error(errorMessage(error, 'Erreur lors du retrait de la recette'))
  } finally {
    removing.value = null
  }
}

async function remove(line: WishlistLine) {
  removing.value = line.id
  try {
    await store.removeLine(line.id)
  } catch (error) {
    toast.error(errorMessage(error, 'Erreur lors du retrait de la ligne'))
  } finally {
    removing.value = null
  }
}
</script>

<template>
  <section class="card wishlist">
    <h4><i class="mdi mdi-star" aria-hidden="true" />Wishlist <small>{{ lines.length + crafts.length }}</small></h4>
    <p v-if="lines.length + crafts.length === 0" class="muted">Elle se remplit avec les améliorations d'un projet et les autres recettes.</p>
    <ul v-else>
      <li v-for="line in lines" :key="line.id">
        <div class="body">
          <ReadinessLabel class="title" :title="line.blueprint ?? line.experimental" :label="lineLabel(line, store.blueprints)" :readiness="shoppingOf(line)?.readiness ?? null" :lines="lines" />
          <small v-if="line.blueprint">
            <span v-for="entry in wantedGrades(line)" :key="entry.grade" class="wanted" :class="`g${entry.grade}`">G{{ entry.grade }}<template v-if="entry.rolls > 1">&nbsp;×{{ entry.rolls }}</template></span>
            <span v-if="line.manualRolls" class="manual" title="Essais réglés à la main">à la main</span>
            <span v-if="line.experimental" class="experimental" :title="line.experimental">+ {{ improvementLabel(store.blueprints, line.target, line.experimental) }}</span>
          </small>
          <small>{{ shipLabel(line) }}<template v-if="line.slot"> · {{ slotLabel(line.slot) }}</template></small>
          <template v-if="shoppingOf(line)">
            <small v-for="engineer in shownEngineers(shoppingOf(line)!)" :key="engineer.name" :class="{ ready: engineer.ready }">
              <i class="mdi" :class="engineer.ready ? 'mdi-check' : 'mdi-lock-outline'" aria-hidden="true" />
              <CopySystemButton :system="systemOf(engineer)" :label="lineEngineerLabel(engineer, shoppingOf(line)!.topGrade)" />
            </small>
            <small v-if="!shoppingOf(line)!.complete" class="warning">Recette absente des données : matériaux non comptés.</small>
          </template>
        </div>
        <template v-if="canEdit">
          <button type="button" class="icon-button" title="Modifier" :disabled="removing !== null" @click="emit('edit', { ...line, rolls: rollsOf(line) })">
            <i class="mdi mdi-pencil-outline" aria-hidden="true" />
          </button>
          <button
            type="button"
            class="icon-button"
            title="Retirer de la wishlist"
            :aria-busy="removing === line.id"
            :disabled="removing !== null"
            @click="remove(line)"
          >
            <i class="mdi mdi-close" aria-hidden="true" />
          </button>
        </template>
      </li>
      <li v-for="craft in crafts" :key="craftId(craft)">
        <div class="body">
          <ReadinessLabel class="title" :label="craftGroup(craft)" :readiness="shoppingOfCraft(craft)?.readiness ?? null" :lines="lines">
            <b v-if="craft.quantity > 1" class="quantity"> ×{{ craft.quantity }}</b>
          </ReadinessLabel>
          <small>
            <span v-if="craft.grade" class="wanted" :class="`g${craft.grade}`">{{ craftGradeLabel(craft) }}</span>
            {{ craftName(craft) }}
          </small>
          <template v-if="shoppingOfCraft(craft)">
            <small v-for="engineer in shownEngineers(shoppingOfCraft(craft)!)" :key="engineer.name" :class="{ ready: engineer.ready }">
              <i class="mdi" :class="engineer.ready ? 'mdi-check' : 'mdi-lock-outline'" aria-hidden="true" />
              <CopySystemButton :system="systemOf(engineer)" :label="lineEngineerLabel(engineer, null)" />
            </small>
            <small v-if="!shoppingOfCraft(craft)!.complete" class="warning">Recette absente des données : matériaux non comptés.</small>
          </template>
        </div>
        <button
          v-if="canEdit"
          type="button"
          class="icon-button"
          title="Retirer de la wishlist"
          :aria-busy="removing === craftId(craft)"
          :disabled="removing !== null"
          @click="removeCraft(craft)"
        >
          <i class="mdi mdi-close" aria-hidden="true" />
        </button>
      </li>
    </ul>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

// Sur plusieurs colonnes quand le bloc est large.
ul { margin: 0; padding: 0; columns: 16rem; column-gap: 1.5rem; }

li {
  display: flex;
  align-items: flex-start;
  gap: 0.15rem;
  margin: 0;
  padding: 0.5rem 0;
  list-style: none;
  break-inside: avoid;
  border-top: 1px solid var(--pico-muted-border-color);
}

.body { display: flex; flex: 1; flex-direction: column; min-width: 0; line-height: 1.4; }
.title { font-size: 0.83rem; }
.quantity { color: #f5a623; font-weight: 600; }
small { font-size: 0.75rem; }
small:not(.ready, .warning) { color: var(--pico-muted-color); }
li .experimental { display: inline-block; }
.wanted { display: inline-block; margin-right: 0.5rem; color: var(--grade-color); font-weight: 600; }
</style>
