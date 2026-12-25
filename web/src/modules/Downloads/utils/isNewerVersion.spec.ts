import { expect, it } from 'vitest'
import { isNewerVersion } from './isNewerVersion'

it('compare les versions nombre par nombre', () => {
  expect(isNewerVersion('2.100.0', '2.97.1')).toBe(true)
  expect(isNewerVersion('2.97.1', '2.97.1')).toBe(false)
  expect(isNewerVersion('2.97.1', '2.98.0')).toBe(false)
})
