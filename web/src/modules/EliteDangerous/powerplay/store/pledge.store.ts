import { defineStore } from 'pinia'
import { ref } from 'vue'

// Puissance du commandant en jeu ; null hors Powerplay ou sans le jeu.
export const usePledgeStore = defineStore('elitePledge', () => {
  const power = ref<string | null>(null)

  function setPower(value: string | null) {
    power.value = value
  }

  return { power, setPower }
})
