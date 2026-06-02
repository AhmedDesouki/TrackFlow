import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import {
  createTask,
  updateTask,
  type CreateTaskRequest,
  type UpdateTaskRequest,
} from '../api/projectsAndClients/tasks'
import { qk } from './queryKeys'

export function useCreateTask(clientId: string, projectId: string) {
  const { session } = useAuth()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (req: CreateTaskRequest) =>
      createTask(session!.accessToken, projectId, req),
    onSuccess: (result) => {
      if (result.kind === 'ok') {
        void queryClient.invalidateQueries({ queryKey: ['clientProjects', clientId] })
        void queryClient.invalidateQueries({ queryKey: qk.dashboard() })
        void queryClient.invalidateQueries({ queryKey: qk.projectOptions() })
      }
    },
  })
}

export function useUpdateTask(clientId: string) {
  const { session } = useAuth()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ taskId, patch }: { taskId: string; patch: UpdateTaskRequest }) =>
      updateTask(session!.accessToken, taskId, patch),
    onSuccess: (result) => {
      if (result.kind === 'ok') {
        void queryClient.invalidateQueries({ queryKey: ['clientProjects', clientId] })
        void queryClient.invalidateQueries({ queryKey: qk.dashboard() })
        void queryClient.invalidateQueries({ queryKey: qk.projectOptions() })
      }
    },
  })
}
