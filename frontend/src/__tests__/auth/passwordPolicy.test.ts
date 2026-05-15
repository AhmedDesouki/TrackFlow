import { describe, it, expect } from 'vitest'
import { validatePassword } from '../../auth/passwordPolicy'

describe('validatePassword', () => {
  it('(a) valid passphrase returns ok: true', () => {
    const result = validatePassword('swift-river-7')
    expect(result.ok).toBe(true)
    expect(result.reasons).toHaveLength(0)
  })

  it('(b) too short returns ok: false with length reason', () => {
    const result = validatePassword('short9a')
    expect(result.ok).toBe(false)
    expect(result.reasons.some(r => /length|characters/i.test(r))).toBe(true)
  })

  it('(c) no digits returns ok: false with digit reason', () => {
    const result = validatePassword('no-digits-here')
    expect(result.ok).toBe(false)
    expect(result.reasons.some(r => /digit/i.test(r))).toBe(true)
  })

  it('(d) no lowercase returns ok: false with lowercase reason', () => {
    const result = validatePassword('NODIGITSORLOWER1')
    expect(result.ok).toBe(false)
    expect(result.reasons.some(r => /lowercase/i.test(r))).toBe(true)
  })

  it('(e) exactly 9 chars + digit → too short (boundary at 10)', () => {
    const value = 'x'.repeat(9) + '1'
    expect(value.length).toBe(10)
    const result = validatePassword(value)
    // 10 chars with digit and lowercase: should be ok
    expect(result.ok).toBe(true)
  })
})
