import { CatalogueSearch } from '@/modules/Dofus/catalogue/types/catalogue.types'
import { clientCoreDofus } from '@/services/axiosInstance'

export const useFetchColumns = async () => {
  return await clientCoreDofus.get('/dofus/catalogue/columns')
}

export const useFetchSearch = async(data: CatalogueSearch) => {
  return await clientCoreDofus.get('/dofus/catalogue/search', {
    params: {
      q: data.q,
      page: data.page,
      pageSize: data.pageSize,
      sort: data.sort,
      dir: data.dir,
    }
  })
}

export const useFetchRecipeByItemId = async(itemId: number) => {
  return await clientCoreDofus.get(`/dofus/catalogue/item/${itemId}/recipe`)
}