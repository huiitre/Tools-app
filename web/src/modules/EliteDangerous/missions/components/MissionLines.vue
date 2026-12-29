<script setup lang="ts">
import { computed } from 'vue'
import { useNow } from '@/composables/useNow'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import type { MissionProgress } from '../objectives/missionObjective.types'
import type { Mission } from '../types/missions.types'
import { missionTimeLeft, sortMissions } from '../utils/missionView'

// Liste des missions, commune à la page et à l'overlay : props seules, la copie revient à celui qui l'affiche.
const props = defineProps<{ missions: Mission[]; progress: Record<number, MissionProgress> }>()
const emit = defineEmits<{ copy: [system: string] }>()
defineSlots<{
  // Avant le titre (case à cocher), puis après la destination.
  before?: (props: { mission: Mission }) => unknown
  details?: (props: { mission: Mission }) => unknown
}>()

const REFRESH_MS = 30_000
const now = useNow(REFRESH_MS)

const lines = computed(() => sortMissions(props.missions).map(mission => ({
  mission,
  timeLeft: missionTimeLeft(mission.expiresAt, now.value),
  state: props.progress[mission.id] ?? null,
})))
</script>

<template>
  <ul class="mission-lines">
    <li v-for="{ mission, timeLeft, state } in lines" :key="mission.id">
      <slot name="before" :mission="mission" />
      <div class="mission">
        <div class="line">
          <span class="title" :title="mission.title">{{ mission.title }}</span>
          <span v-if="timeLeft" class="time" :class="{ urgent: timeLeft.urgent }">{{ timeLeft.label }}</span>
        </div>
        <div class="line second">
          <span v-if="mission.destination" class="destination">
            <button type="button" title="Copier le nom du système" @click="emit('copy', mission.destination.system)">{{ mission.destination.system }}</button>
            <template v-if="mission.destination.station"> · {{ mission.destination.station }}</template>
          </span>
          <span v-else class="destination">{{ mission.faction ?? 'Détails inconnus' }}</span>
          <slot name="details" :mission="mission" />
          <span v-if="mission.reward" class="reward">{{ formatCredits(mission.reward) }} cr</span>
          <span v-if="state" class="progress" :class="{ ready: state.done }">{{ state.label }}</span>
        </div>
      </div>
    </li>
  </ul>
</template>

<style lang="scss" scoped>
.mission-lines { margin: 0; padding: 0; }

li {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  margin: 0;
  list-style: none;
}

.mission { flex: 1; min-width: 0; }

.line {
  display: flex;
  align-items: baseline;
  gap: 0.75rem;
  white-space: nowrap;
}

.title, .destination {
  min-width: 0;
  // Les jambages (g, p, q) ne sont pas coupés.
  line-height: 1.45;
  overflow: hidden;
  text-overflow: ellipsis;
}

.second { font-size: 0.88em; }
.destination { color: var(--pico-muted-color); }

.time, .progress { flex: none; margin-left: auto; font-variant-numeric: tabular-nums; }
.time { color: var(--pico-muted-color); font-size: 0.88em; }
.time.urgent { color: #f0883e; }
.reward { flex: none; color: #f5c542; }
.progress { font-weight: 600; }
.progress.ready { color: #2fae76; }

button {
  width: auto;
  margin: 0;
  padding: 0;
  color: var(--pico-color);
  font: inherit;
  background: none;
  border: none;
  box-shadow: none;
  cursor: copy;

  &:hover { text-decoration: underline; }
}
</style>
