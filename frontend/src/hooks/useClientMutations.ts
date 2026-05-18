import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import {
  createClient,
  updateClient,
  type CreateClientRequest,
  type UpdateClientRequest,
} from '../api/projectsAndClients/clients'
import { qk } from './queryKeys'

export function useCreateClient() {
  const { session } = useAuth()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (req: CreateClientRequest) => createClient(session!.accessToken, req),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ['clients'] })
    },
  })
}

export function useUpdateClient() {
  const { session } = useAuth()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, req }: { id: string; req: UpdateClientRequest }) =>
      updateClient(session!.accessToken, id, req),
    onSuccess: (result) => {
      if (result.kind === 'ok') {
        void queryClient.invalidateQueries({ queryKey: ['clients'] })
        void queryClient.invalidateQueries({ queryKey: qk.client(result.value.id) })
      }
    },
  })
}
