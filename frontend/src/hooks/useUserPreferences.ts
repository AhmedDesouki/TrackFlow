import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { getUserPreferences, updateUserPreferences, type UpdateUserPreferencesRequest } from '../api/projectsAndClients/preferences'
import { qk } from './queryKeys'

export function useUserPreferences() {
  const { session } = useAuth()
  return useQuery({
    queryKey: qk.userPreferences(),
    queryFn: () => getUserPreferences(session!.accessToken),
    enabled: session !== null,
  })
}

export function useUpdateUserPreferences() {
  const { session } = useAuth()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (req: UpdateUserPreferencesRequest) =>
      updateUserPreferences(session!.accessToken, req),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: qk.userPreferences() })
    },
  })
}
