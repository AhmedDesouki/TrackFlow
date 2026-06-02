import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { listClientProjects } from '../api/projectsAndClients/projects'
import { qk } from './queryKeys'

export function useClientProjects(clientId: string | null, showArchived: boolean) {
  const { session } = useAuth()
  return useQuery({
    queryKey: qk.clientProjects(clientId ?? '', showArchived),
    queryFn: () => listClientProjects(session!.accessToken, clientId!, showArchived),
    enabled: session !== null && clientId !== null,
  })
}
