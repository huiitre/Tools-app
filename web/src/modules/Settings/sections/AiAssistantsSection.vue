<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import toast from '@/services/toast'
import type { McpSettings, McpState } from '@/modules/Core/AiTools/aiTools.types'

const state = ref<McpState | null>(null)
const saving = ref(false)

// Le jeton n'est pas affiché : il part directement dans le presse-papiers.
const command = (token: string) =>
  `claude mcp add --scope user --transport http tools ${state.value?.url} --header "Authorization: Bearer ${token}"`
const shownCommand = computed(() => command('••••••••'))

onMounted(async () => {
  state.value = await window.electron?.getMcpState() ?? null
})

async function save(change: Partial<McpSettings>) {
  if (!state.value || !window.electron) return
  saving.value = true
  try {
    state.value = await window.electron.configureMcp({ enabled: state.value.enabled, allowChanges: state.value.allowChanges, ...change })
  } catch {
    toast.error('Réglage non enregistré')
    // Les cases reviennent à l'état réel.
    state.value = await window.electron.getMcpState()
  } finally {
    saving.value = false
  }
}

async function copyCommand() {
  if (!state.value?.token) return
  try {
    await window.electron?.writeClipboard(command(state.value.token))
    toast.success('Commande copiée')
  } catch {
    toast.error('Copie impossible')
  }
}
</script>

<template>
  <section class="ai-assistants">
    <header class="section-header">
      <h3>Assistants IA</h3>
      <p class="section-subtitle">Laisse un assistant comme Claude Code lire tes données de Tools (serveur MCP), sur cet ordinateur seulement.</p>
    </header>

    <div v-if="state" class="card">
      <label>
        <input type="checkbox" role="switch" :checked="state.enabled" :disabled="saving" @change="save({ enabled: !state.enabled })" />
        Activer
      </label>
      <label>
        <input type="checkbox" role="switch" :checked="state.allowChanges" :disabled="saving || !state.enabled" @change="save({ allowChanges: !state.allowChanges })" />
        Autoriser les modifications
      </label>
      <p class="hint">Sans cette autorisation, l'assistant peut seulement lire. Chaque modification est signalée dans Tools.</p>

      <p v-if="state.error" class="error" role="alert">{{ state.error }}</p>

      <template v-if="state.running">
        <p class="hint">À lancer une fois dans un terminal pour relier Claude Code. Tools doit rester ouvert.</p>
        <code class="command">{{ shownCommand }}</code>
        <button type="button" @click="copyCommand">Copier la commande</button>
        <p class="hint">Elle contient ton jeton d'accès : ne la partage pas.</p>
      </template>
    </div>
  </section>
</template>

<style lang="scss" scoped>
.section-header { margin-bottom: 1rem; }

.section-subtitle {
  margin: 0.25rem 0 0;
  opacity: 0.75;
  font-size: 0.9rem;
}

.card {
  margin: 0;
  padding: 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  font-size: 0.85rem;
}

label { margin-bottom: 0.6rem; }

.command {
  display: block;
  margin: 0.25rem 0 0.75rem;
  padding: 0.6rem;
  font-size: 0.8rem;
  overflow-wrap: anywhere;
}

.hint { margin: 0.5rem 0 0.75rem; font-size: 0.8rem; color: var(--pico-muted-color); }
.error { margin: 0.5rem 0; color: var(--pico-del-color); }

button {
  width: auto;
  height: 2rem;
  margin: 0;
  padding: 0 0.9rem;
  font-size: 0.85rem;
}
</style>
