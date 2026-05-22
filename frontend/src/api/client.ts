export type ApiResult<T> =
  | { kind: 'ok';         value: T }
  | { kind: 'credential'; status: 401 }
  | { kind: 'validation'; status: 400 | 409; errors: Record<string, string[]>; problem: unknown }
  | { kind: 'transport';  reason: 'offline' | 'timeout' | 'server-error' }

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5141'

let invalidator: (() => void) | null = null

export function attachSessionInvalidator(fn: () => void) {
  invalidator = fn
}

async function handleResponse<T>(response: Response): Promise<ApiResult<T>> {
  if (response.ok) {
    // 204 No Content has an empty body — resolve to null instead of choking on response.json().
    if (response.status === 204) return { kind: 'ok', value: null as T }
    const value = await response.json() as T
    return { kind: 'ok', value }
  }
  if (response.status === 401) {
    invalidator?.()
    return { kind: 'credential', status: 401 }
  }
  if (response.status === 400 || response.status === 409) {
    const problem = await response.json()
    const status = response.status as 400 | 409
    return { kind: 'validation', status, errors: (problem as { errors?: Record<string, string[]> }).errors ?? {}, problem }
  }
  return { kind: 'transport', reason: 'server-error' }
}

export async function postJson<T>(path: string, body: unknown, accessToken?: string): Promise<ApiResult<T>> {
  try {
    const headers: Record<string, string> = { 'Content-Type': 'application/json' }
    if (accessToken) headers['Authorization'] = `Bearer ${accessToken}`
    const response = await fetch(`${BASE_URL}${path}`, {
      method: 'POST',
      headers,
      body: JSON.stringify(body),
    })
    return handleResponse<T>(response)
  } catch {
    return { kind: 'transport', reason: 'offline' }
  }
}

export async function getJson<T>(path: string, accessToken?: string): Promise<ApiResult<T>> {
  try {
    const headers: Record<string, string> = {}
    if (accessToken) headers['Authorization'] = `Bearer ${accessToken}`
    const response = await fetch(`${BASE_URL}${path}`, { headers })
    return handleResponse<T>(response)
  } catch {
    return { kind: 'transport', reason: 'offline' }
  }
}

export async function patchJson<T>(path: string, body: unknown, accessToken?: string): Promise<ApiResult<T>> {
  try {
    const headers: Record<string, string> = { 'Content-Type': 'application/json' }
    if (accessToken) headers['Authorization'] = `Bearer ${accessToken}`
    const response = await fetch(`${BASE_URL}${path}`, {
      method: 'PATCH',
      headers,
      body: JSON.stringify(body),
    })
    return handleResponse<T>(response)
  } catch {
    return { kind: 'transport', reason: 'offline' }
  }
}

export async function putJson<T>(path: string, body: unknown, accessToken?: string): Promise<ApiResult<T>> {
  try {
    const headers: Record<string, string> = { 'Content-Type': 'application/json' }
    if (accessToken) headers['Authorization'] = `Bearer ${accessToken}`
    const response = await fetch(`${BASE_URL}${path}`, {
      method: 'PUT',
      headers,
      body: JSON.stringify(body),
    })
    return handleResponse<T>(response)
  } catch {
    return { kind: 'transport', reason: 'offline' }
  }
}

export async function deleteRequest(path: string, accessToken?: string): Promise<ApiResult<void>> {
  try {
    const headers: Record<string, string> = {}
    if (accessToken) headers['Authorization'] = `Bearer ${accessToken}`
    const response = await fetch(`${BASE_URL}${path}`, { method: 'DELETE', headers })
    if (response.status === 204) return { kind: 'ok', value: undefined }
    if (response.status === 401) { invalidator?.(); return { kind: 'credential', status: 401 } }
    if (response.status === 404) return { kind: 'validation', status: 400, errors: { id: ['Not found.'] }, problem: null }
    return { kind: 'transport', reason: 'server-error' }
  } catch {
    return { kind: 'transport', reason: 'offline' }
  }
}
