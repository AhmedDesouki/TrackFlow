import type { DashboardProps } from '../../../../product-plan/sections/dashboard/types'
import { getJson } from '../client'

export type DashboardPayload = Omit<DashboardProps,
  | 'onTimerStart' | 'onTimerStop' | 'onLogTime'
  | 'onCreateInvoice' | 'onViewProject' | 'onViewAllActivity'>

export async function fetchDashboard(accessToken: string, tz: string): Promise<DashboardPayload> {
  const result = await getJson<DashboardPayload>(
    `/api/v1/dashboard?tz=${encodeURIComponent(tz)}`,
    accessToken,
  )
  if (result.kind !== 'ok') throw new Error('Failed to load dashboard')
  return result.value
}
