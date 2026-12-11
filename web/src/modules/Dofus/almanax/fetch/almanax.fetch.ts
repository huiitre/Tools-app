import { clientCoreDofus } from '@/services/axiosInstance'

export const useFetchAlmanax = async () => {
  return await clientCoreDofus.get('/dofus/almanax')
}

export const fetchAlmanaxSubscriptions = async (): Promise<number[]> => {
  const { data } = await clientCoreDofus.get('/dofus/almanax/subscriptions')
  return data
}

export const addAlmanaxSubscription = async (almanaxId: number, date: string): Promise<void> => {
  await clientCoreDofus.post('/dofus/almanax/subscriptions', { almanaxId, date })
}

export const removeAlmanaxSubscription = async (almanaxId: number): Promise<void> => {
  await clientCoreDofus.delete(`/dofus/almanax/subscriptions/${almanaxId}`)
}
