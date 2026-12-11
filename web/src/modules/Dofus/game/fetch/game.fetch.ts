import { clientCoreDofus } from '@/services/axiosInstance'
import { GameServerDto, GameVersionDto } from '../types/game.types'

export const useFetchGameServers = async () => {
  return await clientCoreDofus.get<GameServerDto[]>('/dofus/game-servers')
}

export const useFetchGameVersions = async () => {
  return await clientCoreDofus.get<GameVersionDto[]>('/dofus/game-versions')
}
