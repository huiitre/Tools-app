import { clientCoreDofus } from '@/services/axiosInstance'

export const useFetchWorkshopBreeds = async () => {
  return await clientCoreDofus.get('/dofus/workshop/breeds')
}

export const useAddBreedsToWorkshop = async (workshopId: number, breedIds: number[]) => {
  return await clientCoreDofus.post(`/dofus/workshops/${workshopId}/breeds`, breedIds)
}

export const useRemoveBreedFromWorkshop = async (workshopId: number, breedId: number) => {
  return await clientCoreDofus.delete(`/dofus/workshops/${workshopId}/breeds/${breedId}`)
}
