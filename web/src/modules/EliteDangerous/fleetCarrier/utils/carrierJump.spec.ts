import { describe, expect, it } from 'vitest'
import type { CarrierJump, CarrierPosition } from '../types/fleetCarrier.types'
import { carrierJumpProgress, formatCountdown, jumpTarget } from './carrierJump'

const jump: CarrierJump = { systemAddress: 2, systemName: 'B', bodyName: null, departsAt: '2026-12-22T21:12:10Z', cancelled: false, arrivedAt: null, at: '2026-12-22T20:56:56Z' }
const position = (systemAddress: number, at: string): CarrierPosition => ({ systemAddress, systemName: '', x: null, y: null, z: null, at })
const before = position(1, '2026-12-22T19:30:10Z')
const arrived = position(2, '2026-12-22T21:12:10Z')
const at = (time: string) => Date.parse(`2026-12-22T${time}Z`)

describe('déroulé d’un saut de carrier', () => {
  it('passe par chaque phase avec son décompte', () => {
    expect(carrierJumpProgress(jump, before, at('21:00:10'))).toEqual({ phase: 'scheduled', remainingMs: 720_000 })
    expect(carrierJumpProgress(jump, before, at('21:08:50'))).toEqual({ phase: 'lockdown', remainingMs: 200_000 })
    expect(carrierJumpProgress(jump, arrived, at('21:12:10'))).toEqual({ phase: 'jumping', remainingMs: 60_000 })
    expect(carrierJumpProgress(jump, arrived, at('21:13:10'))).toEqual({ phase: 'cooldown', remainingMs: 240_000 })
    expect(carrierJumpProgress(jump, arrived, at('21:17:10')).phase).toBe('ready')
  })

  it('l’arrivée vécue à bord coupe le saut sans attendre la minute', () => {
    const landed = { ...jump, arrivedAt: '2026-12-22T21:12:40Z' }
    expect(carrierJumpProgress(landed, arrived, at('21:12:40'))).toEqual({ phase: 'cooldown', remainingMs: 270_000 })
    expect(carrierJumpProgress(landed, before, at('21:17:10')).phase).toBe('ready')
  })

  it('annulé ou absent : prêt ; jamais arrivé dans le journal : à confirmer', () => {
    expect(carrierJumpProgress({ ...jump, cancelled: true }, before, at('21:00:00')).phase).toBe('ready')
    expect(carrierJumpProgress(null, before, at('21:00:00')).phase).toBe('ready')
    expect(carrierJumpProgress(jump, before, at('22:00:00')).phase).toBe('unconfirmed')
    expect(carrierJumpProgress(jump, position(3, '2026-12-22T21:40:00Z'), at('22:00:00')).phase).toBe('ready')
  })

  it('nomme le saut demandé, puis l’étape suivante une fois arrivé', () => {
    expect(jumpTarget('ready', jump, 'C')).toEqual({ label: 'Prêt à sauter vers', systemName: 'C' })
    expect(jumpTarget('jumping', jump, 'C').systemName).toBe('B')
    expect(jumpTarget('cooldown', jump, 'C').systemName).toBe('C')
    expect(jumpTarget('cooldown', jump, null).systemName).toBeNull()
  })

  it('écrit le décompte', () => {
    expect(formatCountdown(200_000)).toBe('3:20')
    expect(formatCountdown(3_725_000)).toBe('1:02:05')
  })
})
