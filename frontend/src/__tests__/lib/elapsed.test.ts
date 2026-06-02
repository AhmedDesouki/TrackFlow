import { describe, it, expect } from 'vitest'
import { elapsedSecondsFrom } from '../../lib/elapsed'

describe('elapsedSecondsFrom', () => {
  it('returns 0 when now equals startedAt', () => {
    const t = '2026-05-22T10:00:00.000Z'
    expect(elapsedSecondsFrom(t, new Date(t))).toBe(0)
  })

  it('returns 60 for exactly 1 minute later', () => {
    const start = '2026-05-22T10:00:00.000Z'
    const now = new Date('2026-05-22T10:01:00.000Z')
    expect(elapsedSecondsFrom(start, now)).toBe(60)
  })

  it('never returns negative when now is before startedAt', () => {
    const start = '2026-05-22T10:01:00.000Z'
    const now = new Date('2026-05-22T10:00:00.000Z')
    expect(elapsedSecondsFrom(start, now)).toBe(0)
  })
})
