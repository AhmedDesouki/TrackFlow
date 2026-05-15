import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'
import { readSession, writeSession, clearSession, type Session } from './sessionStorage'
import { postJson, attachSessionInvalidator, type ApiResult } from '../api/client'

interface AuthResponseDTO {
  accessToken: string
  tokenType: 'Bearer'
  expiresAt: string
  userId: string
  email: string
}

export interface AuthContextValue {
  session: Session | null
  isLoading: boolean
  signIn: (email: string, password: string) => Promise<ApiResult<Session>>
  register: (email: string, password: string) => Promise<ApiResult<Session>>
  signOut: () => void
}

const Ctx = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    const stored = readSession()
    if (stored) setSession(stored)
    setIsLoading(false)

    attachSessionInvalidator(() => {
      clearSession()
      setSession(null)
    })
  }, [])

  async function signIn(email: string, password: string): Promise<ApiResult<Session>> {
    const result = await postJson<AuthResponseDTO>('/api/v1/auth/login', { email, password })
    if (result.kind === 'ok') {
      const s: Session = {
        accessToken: result.value.accessToken,
        tokenType: 'Bearer',
        userId: result.value.userId,
        email: result.value.email,
        expiresAt: new Date(result.value.expiresAt),
      }
      writeSession(s)
      setSession(s)
      return { kind: 'ok', value: s }
    }
    return result as ApiResult<Session>
  }

  async function register(email: string, password: string): Promise<ApiResult<Session>> {
    const result = await postJson<AuthResponseDTO>('/api/v1/auth/register', { email, password })
    if (result.kind === 'ok') {
      const s: Session = {
        accessToken: result.value.accessToken,
        tokenType: 'Bearer',
        userId: result.value.userId,
        email: result.value.email,
        expiresAt: new Date(result.value.expiresAt),
      }
      writeSession(s)
      setSession(s)
      return { kind: 'ok', value: s }
    }
    return result as ApiResult<Session>
  }

  function signOut() {
    clearSession()
    setSession(null)
  }

  return (
    <Ctx.Provider value={{ session, isLoading, signIn, register, signOut }}>
      {children}
    </Ctx.Provider>
  )
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(Ctx)
  if (!ctx) throw new Error('useAuth must be used within an AuthProvider')
  return ctx
}
