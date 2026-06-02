import { getJson, postJson, patchJson, type ApiResult } from '../client'

export interface ClientListItem {
  id: string
  name: string
  industry: string
  avatarColor: string
  activeProjectCount: number
  totalProjectCount: number
}

export interface ProjectCountByStatus {
  active: number
  onHold: number
  completed: number
  archived: number
}

export interface ClientStats {
  projectCountByStatus: ProjectCountByStatus
  totalHours: number
  totalAmount: number
}

export interface ClientWithStats {
  id: string
  name: string
  industry: string
  email: string
  phone: string | null
  website: string | null
  notes: string
  avatarColor: string
  createdAt: string
  stats: ClientStats
}

export interface CreateClientRequest {
  name: string
  industry: string
  email: string
  phone?: string | null
  website?: string | null
  notes?: string | null
  avatarColor?: string | null
}

export interface UpdateClientRequest {
  name?: string | null
  industry?: string | null
  email?: string | null
  phone?: string | null
  website?: string | null
  notes?: string | null
}

export function listClients(token: string, search?: string): Promise<ApiResult<ClientListItem[]>> {
  const qs = search ? `?search=${encodeURIComponent(search)}` : ''
  return getJson<ClientListItem[]>(`/api/v1/clients${qs}`, token)
}

export function getClient(token: string, id: string): Promise<ApiResult<ClientWithStats>> {
  return getJson<ClientWithStats>(`/api/v1/clients/${id}`, token)
}

export function createClient(token: string, req: CreateClientRequest): Promise<ApiResult<ClientWithStats>> {
  return postJson<ClientWithStats>('/api/v1/clients', req, token)
}

export function updateClient(token: string, id: string, req: UpdateClientRequest): Promise<ApiResult<ClientWithStats>> {
  return patchJson<ClientWithStats>(`/api/v1/clients/${id}`, req, token)
}

export interface ProjectTimeSummaryEntry {
  projectId: string
  projectName: string
  hours: number
  amount: number
  billableHours: number
  nonBillableHours: number
}

export interface ClientTimeSummary {
  totalHours: number
  billableHours: number
  nonBillableHours: number
  totalAmount: number
  byProject: ProjectTimeSummaryEntry[]
}

export function getClientTimeSummary(token: string, id: string): Promise<ApiResult<ClientTimeSummary>> {
  return getJson<ClientTimeSummary>(`/api/v1/clients/${id}/time-summary`, token)
}
