import { clientCoreDofus } from '@/services/axiosInstance'

export const useFetchWorkshopJobs = async () => {
  return await clientCoreDofus.get('/dofus/workshop/jobs')
}

export const useAddJobsToWorkshop = async (workshopId: number, jobIds: number[]) => {
  return await clientCoreDofus.post(`/dofus/workshops/${workshopId}/jobs`, jobIds)
}

export const useRemoveJobFromWorkshop = async (workshopId: number, jobId: number) => {
  return await clientCoreDofus.delete(`/dofus/workshops/${workshopId}/jobs/${jobId}`)
}
