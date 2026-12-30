<script setup lang="ts">
import type { ModuleSetting, SettingValue } from './moduleSettings.types'

defineProps<{ setting: ModuleSetting }>()
const value = defineModel<SettingValue>({ required: true })
</script>

<template>
  <div class="setting-field">
    <label v-if="setting.kind === 'BOOLEAN'">
      <input v-model="value" type="checkbox" role="switch" />
      {{ setting.label }}
    </label>

    <label v-else>
      {{ setting.label }}
      <select v-if="setting.kind === 'CHOICE'" v-model="value" class="control">
        <option v-for="option in setting.constraints.options" :key="option" :value="option">{{ option }}</option>
      </select>
      <input
        v-else-if="setting.kind === 'INTEGER' || setting.kind === 'DECIMAL'"
        v-model.number="value"
        class="control number"
        type="number"
        :min="setting.constraints.min"
        :max="setting.constraints.max"
        :step="setting.kind === 'INTEGER' ? 1 : 'any'"
        required
      />
      <input
        v-else
        v-model="value"
        class="control"
        type="text"
        :maxlength="setting.constraints.maxLength ?? undefined"
        :required="!setting.constraints.allowEmpty"
      />
    </label>

    <p v-if="setting.description" class="hint">{{ setting.description }}</p>
  </div>
</template>

<style lang="scss" scoped>
label { margin: 0; }

.control {
  display: block;
  height: 2rem;
  margin: 0.25rem 0 0;
  padding: 0 0.6rem;
  font-size: 0.85rem;

  &.number { width: 6rem; }
}

select.control { width: auto; padding-right: 2rem; }

.hint {
  margin: 0.25rem 0 0;
  font-size: 0.8rem;
  color: var(--pico-muted-color);
}
</style>
