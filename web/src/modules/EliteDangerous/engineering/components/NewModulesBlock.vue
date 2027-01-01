<script setup lang="ts">
import { computed } from 'vue'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import { useModuleStorageStore } from '@/modules/EliteDangerous/ship/store/moduleStorage.store'
import type { BuildSheet } from '../types/outfitting.types'
import { newModules, type NewModule } from '../utils/newModules'
import { moduleVariant } from '../utils/shipBuild'
import ModuleSellersBlock from './ModuleSellersBlock.vue'

// Modules d'un projet que son vaisseau de départ n'a pas ; rien ne s'affiche s'il n'y en a aucun.
// shipToBuy : vaisseau à acheter avec les modules, null s'il est possédé. project : projet enregistré, les stations sont cherchées dès son ouverture.
const props = defineProps<{ sheet: BuildSheet; start: BuildSheet; startLabel: string; unsaved: boolean; shipToBuy: string | null; project: boolean }>()

const storage = useModuleStorageStore()
const lines = computed(() => newModules(props.sheet, props.start, storage.storage?.modules ?? []))

const ownedLabel = (line: NewModule) =>
  `${line.owned < line.count ? `${line.owned} sur ${line.count} déjà possédé${line.owned > 1 ? 's' : ''}` : 'Déjà possédé'} · ${line.systems.join(', ')}`
</script>

<template>
  <section v-if="lines.length > 0" class="card new-modules">
    <h4><i class="mdi mdi-plus-box-outline" aria-hidden="true" />Nouveaux modules <small>{{ startLabel }}<template v-if="unsaved"> · non enregistré</template></small></h4>
    <ul>
      <li v-for="line in lines" :key="line.module.key">
        <span class="count">{{ line.count }}</span>
        <span class="name">
          {{ displayName(line.module) }} <small>{{ moduleVariant(line.module) }}<template v-if="line.module.preEngineered"> · préconçu</template></small>
          <small v-if="line.module.nameFr" class="english">{{ line.module.name }}</small>
        </span>
        <span v-if="line.owned > 0" class="owned ready">{{ ownedLabel(line) }}</span>
        <span class="price">{{ formatCredits(line.module.price) }}<template v-if="line.count > 1"> l'unité</template></span>
      </li>
    </ul>
    <ModuleSellersBlock :modules="lines" :ship="shipToBuy" :automatic="project" />
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

// Sous les modules du vaisseau.
.new-modules {
  grid-column: 2;

  @media (max-width: 760px) { grid-column: 1; }
}

ul { margin: 0; padding: 0; }

li {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 0 0.75rem;
  margin: 0;
  padding: 0.25rem 0.4rem;
  font-size: 0.82rem;
  list-style: none;
  border-top: 1px solid var(--pico-muted-border-color);
}

.count { min-width: 1.2rem; font-variant-numeric: tabular-nums; text-align: right; }
.name { flex: 1 1 14rem; min-width: 0; overflow-wrap: anywhere; }
.name small, .price { color: var(--pico-muted-color); font-size: 0.75rem; }
.english { margin-left: 0.4rem; }
.owned { font-size: 0.75rem; }
.price { min-width: 5rem; font-variant-numeric: tabular-nums; text-align: right; }
</style>
