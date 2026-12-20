<script setup lang="ts">
import type { UnsoldReminder } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'

// Rappel à quai d'une station Vista Genomics : ce qu'il reste à vendre. Partagé par la page et l'overlay.
defineProps<{ reminder: UnsoldReminder }>()
</script>

<template>
  <div class="unsold-reminder">
    <i class="mdi mdi-dna" aria-hidden="true" />
    <span>Exobiologie à vendre : {{ reminder.count }} analyse{{ reminder.count > 1 ? 's' : '' }}</span>
    <strong>{{ formatCredits(reminder.total) }}</strong>
  </div>
</template>

<style lang="scss" scoped>
.unsold-reminder {
  display: flex;
  align-items: center;
  gap: 0.45rem;

  .mdi { color: #3ecf8e; }
  strong { color: #f5c542; }
}
</style>
