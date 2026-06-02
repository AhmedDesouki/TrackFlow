import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { getClient } from '../api/projectsAndClients/clients'
import { qk } from './queryKeys'

export function useClient(clientId: string | null) {
  const { session } = useAuth()
  return useQuery({
    queryKey: qk.client(clientId ?? ''),
    queryFn: () => getClient(session!.accessToken, clientId!),
    enabled: session !== null && clientId !== null,
  })
}
