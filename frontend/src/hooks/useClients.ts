import { useQuery, keepPreviousData } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { listClients } from '../api/projectsAndClients/clients'
import { qk } from './queryKeys'

export function useClients(search?: string) {
  const { session } = useAuth()
  return useQuery({
    queryKey: qk.clients(search),
    queryFn: () => listClients(session!.accessToken, search),
    placeholderData: keepPreviousData,
    enabled: session !== null,
  })
}
