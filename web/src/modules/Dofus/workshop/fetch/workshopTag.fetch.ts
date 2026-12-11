import { clientCoreDofus } from '@/services/axiosInstance'

export const useFetchWorkshopTags = async () => {
  return await clientCoreDofus.get('/dofus/workshop/tags')
}

export const useCreateWorkshopTag = async (data: { name: string; color: string }) => {
  return await clientCoreDofus.post('/dofus/workshop/tags', data)
}

export const useUpdateWorkshopTag = async (tagId: number, data: { name: string; color: string }) => {
  return await clientCoreDofus.patch(`/dofus/workshop/tags/${tagId}`, data)
}

export const useDeleteWorkshopTag = async (tagId: number) => {
  return await clientCoreDofus.delete(`/dofus/workshop/tags/${tagId}`)
}

export const useAddTagsToWorkshop = async (workshopId: number, tagIds: number[]) => {
  return await clientCoreDofus.post(`/dofus/workshops/${workshopId}/tags`, tagIds)
}

export const useRemoveTagFromWorkshop = async (workshopId: number, tagId: number) => {
  return await clientCoreDofus.delete(`/dofus/workshops/${workshopId}/tags/${tagId}`)
}