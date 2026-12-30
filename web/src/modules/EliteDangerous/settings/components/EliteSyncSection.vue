<script setup lang="ts">
import { useEddnStore } from '@/modules/EliteDangerous/eddn/store/eddn.store'

// Réglage propre à ce poste, appliqué aussitôt. L'écoute du serveur se règle dans le bloc des administrateurs.
const eddn = useEddnStore()
</script>

<template>
  <section v-if="eddn.activity?.available">
    <h3>Synchronisation</h3>
    <div class="card">
      <label>
        <input type="checkbox" role="switch" :checked="eddn.receiving" @change="eddn.toggleReceiving" />
        Recevoir EDDN sur ce poste
      </label>
      <p class="hint">Affiche en direct les données que les joueurs partagent. Ne change rien pour les autres utilisateurs.</p>
    </div>
  </section>
</template>

<style lang="scss" scoped>
h3 { margin-bottom: 1rem; }

.card {
  padding: 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  font-size: 0.85rem;
}

label { margin: 0; }

.hint {
  margin: 0.25rem 0 0;
  font-size: 0.8rem;
  color: var(--pico-muted-color);
}
</style>
