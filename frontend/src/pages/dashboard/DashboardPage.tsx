import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Dashboard } from '../../../../product-plan/sections/dashboard/components'
import { useDashboard } from '../../hooks/useDashboard'
import { useTimerMutations } from '../../hooks/useTimeTracker'
import { DashboardErrorState } from './DashboardErrorState'
import { elapsedSecondsFrom } from '../../lib/elapsed'

export function DashboardPage() {
  const navigate = useNavigate()
  const dashboardQuery = useDashboard()
  const { stopMutation } = useTimerMutations()

  const [now, setNow] = useState(() => new Date())
  useEffect(() => {
    const id = setInterval(() => setNow(new Date()), 1000)
    return () => clearInterval(id)
  }, [])

  if (dashboardQuery.isLoading) {
    return <div className="min-h-full bg-slate-50 dark:bg-slate-950" aria-busy="true" />
  }
  if (dashboardQuery.isError) {
    return <DashboardErrorState onRetry={() => dashboardQuery.refetch()} />
  }
  const data = dashboardQuery.data!

  const liveActiveTimer = data.activeTimer
    ? { ...data.activeTimer, elapsedSeconds: elapsedSecondsFrom(data.activeTimer.startedAt, now) }
    : null

  return (
    <Dashboard
      activeTimer={liveActiveTimer}
      daySummary={data.daySummary}
      weekSummary={data.weekSummary}
      activeProjects={data.activeProjects}
      recentActivity={data.recentActivity}
      onTimerStart={() => navigate('/time-tracker')}
      onTimerStop={() => stopMutation.mutate(undefined)}
      onLogTime={() => navigate('/time-tracker')}
      onCreateInvoice={() => { /* wired in US5 */ }}
      onViewProject={(projectId) => navigate(`/projects?projectId=${projectId}`)}
      onViewAllActivity={() => { /* wired in US4 */ }}
    />
  )
}
