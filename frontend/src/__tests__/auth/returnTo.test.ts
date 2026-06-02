import { describe, it, expect } from 'vitest'
import { validateReturnTo } from '../../auth/returnTo'

describe('validateReturnTo', () => {
  it('null → /dashboard', () => {
    expect(validateReturnTo(null)).toBe('/dashboard')
  })

  it('"" → /dashboard', () => {
    expect(validateReturnTo('')).toBe('/dashboard')
  })

  it('/dashboard → /dashboard (allowed)', () => {
    expect(validateReturnTo('/dashboard')).toBe('/dashboard')
  })

  it('/projects → /projects (allowed)', () => {
    expect(validateReturnTo('/projects')).toBe('/projects')
  })

  it('/projects/123 → /projects/123 (sub-path allowed)', () => {
    expect(validateReturnTo('/projects/123')).toBe('/projects/123')
  })

  it('//evil.example/dashboard → /dashboard (rule 4: protocol-relative)', () => {
    expect(validateReturnTo('//evil.example/dashboard')).toBe('/dashboard')
  })

  it('https://evil.example/dashboard → /dashboard (rule 5: contains colon)', () => {
    expect(validateReturnTo('https://evil.example/dashboard')).toBe('/dashboard')
  })

  it('javascript:alert(1) → /dashboard (rule 5: contains colon)', () => {
    expect(validateReturnTo('javascript:alert(1)')).toBe('/dashboard')
  })

  it('/admin → /dashboard (rule 6: not in allow list)', () => {
    expect(validateReturnTo('/admin')).toBe('/dashboard')
  })

  it('dashboard (no leading /) → /dashboard (rule 3)', () => {
    expect(validateReturnTo('dashboard')).toBe('/dashboard')
  })
})
