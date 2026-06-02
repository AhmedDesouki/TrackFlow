import { postJson, patchJson, type ApiResult } from '../client'
import type { ProjectTask } from './projects'

export interface CreateTaskRequest {
  name: string
  type: 'category' | 'deliverable'
  status?: 'open' | 'in-progress' | 'done'
  billable?: boolean
  assignee?: string | null
  estimatedHours?: number | null
  dueDate?: string | null
}

export interface UpdateTaskRequest {
  name?: string
  status?: 'open' | 'in-progress' | 'done'
  billable?: boolean
  assignee?: string | null
  estimatedHours?: number | null
  dueDate?: string | null
}

export function createTask(
  token: string,
  projectId: string,
  req: CreateTaskRequest,
): Promise<ApiResult<ProjectTask>> {
  return postJson<ProjectTask>(`/api/v1/projects/${projectId}/tasks`, req, token)
}

export function updateTask(
  token: string,
  taskId: string,
  patch: UpdateTaskRequest,
): Promise<ApiResult<ProjectTask>> {
  return patchJson<ProjectTask>(`/api/v1/tasks/${taskId}`, patch, token)
}
