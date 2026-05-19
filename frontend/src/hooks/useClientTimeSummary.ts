import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { getClientTimeSummary } from '../api/projectsAndClients/clients'
import { qk } from './queryKeys'

export function useClientTimeSummary(clientId: string | null) {
  const { session } = useAuth()
  return useQuery({
    queryKey: qk.clientTimeSummary(clientId ?? ''),
    queryFn: () => getClientTimeSummary(session!.accessToken, clientId!),
    enabled: session !== null && clientId !== null,
  })
}
