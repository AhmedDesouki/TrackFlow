import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { fetchDashboard } from '../api/dashboard/dashboard'
import { detectTimeZone } from '../lib/timezone'
import { qk } from './queryKeys'

export function useDashboard() {
  const { session } = useAuth()
  return useQuery({
    queryKey: qk.dashboard(),
    queryFn: () => fetchDashboard(session!.accessToken, detectTimeZone()),
    enabled: !!session,
    refetchInterval: 60_000,
    refetchIntervalInBackground: false,
    refetchOnWindowFocus: true,
    staleTime: 0,
  })
}
