import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import {
  createProject,
  updateProject,
  type CreateProjectRequest,
  type UpdateProjectRequest,
} from '../api/projectsAndClients/projects'
import { qk } from './queryKeys'

export function useCreateProject(clientId: string) {
  const { session } = useAuth()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (req: CreateProjectRequest) =>
      createProject(session!.accessToken, clientId, req),
    onSuccess: (result) => {
      if (result.kind === 'ok') {
        void queryClient.invalidateQueries({ queryKey: ['clientProjects', clientId] })
        void queryClient.invalidateQueries({ queryKey: qk.client(clientId) })
        void queryClient.invalidateQueries({ queryKey: qk.clients() })
        void queryClient.invalidateQueries({ queryKey: qk.dashboard() })
        void queryClient.invalidateQueries({ queryKey: qk.projectOptions() })
      }
    },
  })
}

export function useUpdateProject(clientId: string) {
  const { session } = useAuth()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ projectId, patch }: { projectId: string; patch: UpdateProjectRequest }) =>
      updateProject(session!.accessToken, projectId, patch),
    onSuccess: (result) => {
      if (result.kind === 'ok') {
        void queryClient.invalidateQueries({ queryKey: ['clientProjects', clientId] })
        void queryClient.invalidateQueries({ queryKey: qk.client(clientId) })
        void queryClient.invalidateQueries({ queryKey: qk.clients() })
        void queryClient.invalidateQueries({ queryKey: qk.dashboard() })
        void queryClient.invalidateQueries({ queryKey: qk.projectOptions() })
      }
    },
  })
}
