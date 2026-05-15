export interface Session {
  accessToken: string
  tokenType: 'Bearer'
  userId: string
  email: string
  expiresAt: Date
}

const KEY = 'trackflow.session.v1'

export function readSession(): Session | null {
  const raw = localStorage.getItem(KEY)
  if (!raw) return null
  try {
    const parsed = JSON.parse(raw)
    if (
      typeof parsed.accessToken !== 'string' ||
      typeof parsed.tokenType !== 'string' ||
      typeof parsed.userId !== 'string' ||
      typeof parsed.email !== 'string' ||
      typeof parsed.expiresAt !== 'string'
    ) {
      clearSession()
      return null
    }
    if (parsed.tokenType !== 'Bearer') {
      clearSession()
      return null
    }
    const expiresAt = new Date(parsed.expiresAt)
    if (isNaN(expiresAt.getTime()) || expiresAt <= new Date()) {
      clearSession()
      return null
    }
    return {
      accessToken: parsed.accessToken,
      tokenType: 'Bearer',
      userId: parsed.userId,
      email: parsed.email,
      expiresAt,
    }
  } catch {
    clearSession()
    return null
  }
}

export function writeSession(s: Session): void {
  const value = {
    accessToken: s.accessToken,
    tokenType: s.tokenType,
    userId: s.userId,
    email: s.email,
    expiresAt: s.expiresAt.toISOString(),
  }
  localStorage.setItem(KEY, JSON.stringify(value))
}

export function clearSession(): void {
  localStorage.removeItem(KEY)
}
