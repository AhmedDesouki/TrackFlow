import { getJson, postJson, patchJson, type ApiResult } from '../client'

export type ProjectStatus = 'active' | 'on-hold' | 'completed' | 'archived'
export type BudgetType = 'time' | 'money'

export interface Budget {
  type: BudgetType
  amount: number
}

export interface HealthIndicators {
  burnPercent: number
  isOverBudget: boolean
  daysUntilDeadline: number
}

export interface ProjectTask {
  id: string
  projectId: string
  name: string
  type: 'category' | 'deliverable'
  status: 'open' | 'in-progress' | 'done'
  billable: boolean
  assignee: string | null
  estimatedHours?: number
  loggedHours: number
  dueDate: string | null
}

export interface Project {
  id: string
  clientId: string
  name: string
  description: string
  status: ProjectStatus
  budget: Budget
  hourlyRate: number
  loggedHours: number
  loggedAmount: number
  billableHours: number
  startDate: string
  deadline: string
  teamMembers: string[]
  tasks: ProjectTask[]
  health: HealthIndicators
  colorAccent: string
}

export interface CreateProjectRequest {
  name: string
  description?: string
  status?: ProjectStatus
  budget: Budget
  hourlyRate: number
  startDate: string
  deadline: string
  teamMembers?: string[]
}

export interface UpdateProjectRequest {
  name?: string
  description?: string
  status?: ProjectStatus
  budget?: Budget
  hourlyRate?: number
  startDate?: string
  deadline?: string
  teamMembers?: string[]
  colorAccent?: string
}

export function listClientProjects(
  token: string,
  clientId: string,
  showArchived: boolean,
): Promise<ApiResult<Project[]>> {
  return getJson<Project[]>(
    `/api/v1/clients/${clientId}/projects?showArchived=${showArchived}`,
    token,
  )
}

export function createProject(
  token: string,
  clientId: string,
  req: CreateProjectRequest,
): Promise<ApiResult<Project>> {
  return postJson<Project>(`/api/v1/clients/${clientId}/projects`, req, token)
}

export function updateProject(
  token: string,
  projectId: string,
  patch: UpdateProjectRequest,
): Promise<ApiResult<Project>> {
  return patchJson<Project>(`/api/v1/projects/${projectId}`, patch, token)
}
