import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest'
import { readSession, writeSession, clearSession, type Session } from '../../auth/sessionStorage'

const KEY = 'trackflow.session.v1'

const futureDate = new Date(Date.now() + 3600 * 1000)

const validSession: Session = {
  accessToken: 'eyJhbGc.test.token',
  tokenType: 'Bearer',
  userId: '9b3a1f2c-7b1d-4a13-9b30-7f1a2c3d4e5f',
  email: 'alice@example.com',
  expiresAt: futureDate,
}

beforeEach(() => {
  localStorage.clear()
})

describe('sessionStorage', () => {
  it('(a) round-trips a valid session', () => {
    writeSession(validSession)
    const result = readSession()
    expect(result).not.toBeNull()
    expect(result!.accessToken).toBe(validSession.accessToken)
    expect(result!.tokenType).toBe('Bearer')
    expect(result!.userId).toBe(validSession.userId)
    expect(result!.email).toBe(validSession.email)
    expect(result!.expiresAt.getTime()).toBe(validSession.expiresAt.getTime())
  })

  it('(b) returns null when key is absent', () => {
    expect(readSession()).toBeNull()
  })

  it('(c) returns null and removes key when JSON is malformed', () => {
    localStorage.setItem(KEY, 'not-valid-json{{{')
    expect(readSession()).toBeNull()
    expect(localStorage.getItem(KEY)).toBeNull()
  })

  it('(d) returns null when tokenType !== Bearer', () => {
    const raw = { ...validSession, tokenType: 'Basic', expiresAt: futureDate.toISOString() }
    localStorage.setItem(KEY, JSON.stringify(raw))
    expect(readSession()).toBeNull()
    expect(localStorage.getItem(KEY)).toBeNull()
  })

  it('(e) returns null when expiresAt is in the past', () => {
    vi.useFakeTimers()
    const past = new Date(2020, 0, 1)
    vi.setSystemTime(new Date(2026, 0, 1))
    const raw = { ...validSession, expiresAt: past.toISOString() }
    localStorage.setItem(KEY, JSON.stringify(raw))
    const result = readSession()
    expect(result).toBeNull()
    expect(localStorage.getItem(KEY)).toBeNull()
    vi.useRealTimers()
  })
})
