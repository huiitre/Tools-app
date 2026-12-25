import { isNavigationFailure, NavigationFailureType, type Router } from 'vue-router'
import type { AiPage, AiTool } from './aiTools.types'
import { unsavedWork } from './unsavedWork'

// Seul outil qui change de page, pour tous les modules : chacun déclare les siennes dans ses `pages`.
export function showPageTool(pages: AiPage[], router: Router): AiTool {
  return {
    name: 'tools_show_page',
    title: 'Afficher une page',
    description: `Affiche une page de Tools sur l'écran de l'utilisateur, au besoin directement sur un élément. Seulement s'il demande à voir quelque chose (« montre-moi… »). Pages : ${pages.map(page => `${page.name} : ${page.description}`).join(' ')}`,
    // Aucune donnée modifiée : reste permis sans autorisation d'écriture.
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        page: { type: 'string', enum: pages.map(page => page.name), description: 'Page à afficher.' },
        item: { type: 'string', minLength: 1, maxLength: 200, description: 'Élément à ouvrir, par son nom, pour les pages qui le permettent.' },
      },
      required: ['page'],
      additionalProperties: false,
    },
    run: async (args: { page: string; item?: string }) => {
      const page = pages.find(candidate => candidate.name === args.page)
      if (!page) throw new Error(`Page inconnue : ${args.page}.`)
      if (args.item && !page.findItem) throw new Error(`La page ${page.name} ne s'ouvre pas sur un élément : retire item.`)
      await page.check?.()
      const found = args.item && page.findItem ? await page.findItem(args.item) : null

      const work = unsavedWork()
      if (work) throw new Error(`Page non changée, l'utilisateur a une saisie en cours : ${work}. Demande-lui de l'enregistrer ou de la fermer.`)
      const route = found?.route ?? page.route
      const failure = await router.push({ name: route, params: found?.params, query: { ...page.query, ...found?.query } })
      // Une page interdite renvoie ailleurs sans signaler d'échec ; une page déjà ouverte n'en est pas un.
      if ((failure && !isNavigationFailure(failure, NavigationFailureType.duplicated)) || router.currentRoute.value.name !== route) throw new Error("La page n'a pas pu s'afficher.")
      return { shown: page.name, item: found?.label }
    },
  }
}
