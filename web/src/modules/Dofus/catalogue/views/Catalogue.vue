<script setup lang="ts">
import { onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import CatalogueToolbar from '@/modules/Dofus/catalogue/components/CatalogueToolbar.vue'
import CatalogueHeader from '@/modules/Dofus/catalogue/components/CatalogueHeader.vue'
import CatalogueRow from '@/modules/Dofus/catalogue/components/CatalogueRow.vue'
import { useFetchColumns } from '@/modules/Dofus/catalogue/fetch/catalogue.fetch'
import { useCatalogueStore } from '@/modules/Dofus/catalogue/catalogue.store'
import { useDofusStore } from '@/modules/Dofus/dofus.store'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'

const catalogueStore = useCatalogueStore()
const dofusStore = useDofusStore()

const maxDepth = 6

/* =========================
   INIT
========================= */

onMounted(async () => {
  try {
    const { data: columns } = await useFetchColumns()
    catalogueStore.hydrateColumns(columns)
  } catch (e: any) {
    toast.error(errorMessage(e, 'Erreur chargement colonnes'))
  }
})

watch(
  () => [
    catalogueStore.q,
    catalogueStore.page,
    catalogueStore.pageSize,
    catalogueStore.sort,
    catalogueStore.dir,
  ],
  () => {
    if (catalogueStore.q === null ||catalogueStore.q.length === 0) return;
    catalogueStore.search()
  },
)

//* ?q=<texte> : recherche demandée par un assistant IA, page déjà ouverte ou non. L'adresse est ensuite vidée.
const route = useRoute()
const router = useRouter()

watch(
  () => route.query.q,
  (requested) => {
    if (typeof requested !== 'string') return
    catalogueStore.setQuery(requested)
    router.replace({ query: {} })
  },
  { immediate: true },
)

//* Changement de jeu : la recherche est relancée dès que le serveur du nouveau jeu est choisi,
//* car c'est le serveur envoyé à l'API qui désigne le jeu.
let gameChanged = false

watch(
  () => dofusStore.currentGameVersionId,
  (newId, oldId) => {
    if (oldId !== null && newId !== oldId) gameChanged = true
  },
)

watch(
  () => dofusStore.currentGameServer,
  (server) => {
    if (!gameChanged || server === null) return
    gameChanged = false

    if (catalogueStore.q === null || catalogueStore.q.length === 0) return
    //* Retour en page 1 : le watch ci-dessus relance alors la recherche.
    if (catalogueStore.page !== 1) catalogueStore.setPage(1)
    else catalogueStore.search()
  },
)
</script>

<template>
  <main id="dofus-catalogue">
    <CatalogueToolbar />

    <CatalogueHeader :depth="0" />

    <template
      v-for="item in catalogueStore.items"
      :key="item.id"
    >
      <CatalogueRow
        :item="item"
        :depth="0"
        :maxDepth="maxDepth"
      />
    </template>
  </main>
</template>

<style scoped lang="scss">
#dofus-catalogue {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
  font-size: 0.85rem;
}
</style>