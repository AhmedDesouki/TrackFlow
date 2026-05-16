import { useState } from 'react'
import { Timer, LayoutGrid, Plus } from 'lucide-react'
import type { TimeTrackerProps } from '../types'
import { TimerPanel } from './TimerPanel'
import { ActivityTimeline } from './ActivityTimeline'
import { InsightsSidebar } from './InsightsSidebar'
import { TimesheetView } from './TimesheetView'

type ActiveTab = 'tracker' | 'timesheet'

export function TimeTracker({
  activeTimer,
  timeEntries,
  gapSuggestions,
  projects,
  insightsSummary,
  timesheetWeek,
  onTimerStart,
  onTimerStop,
  onTimerUpdate,
  onEntryCreate,
  onEntryUpdate,
  onEntryDelete,
  onGapLog,
  onGapDismiss,
  onTimesheetCellUpdate,
  initialTab = 'tracker',
  onTabChange,
}: TimeTrackerProps) {
  const [tab, setTab] = useState<ActiveTab>(initialTab)

  const handleTabChange = (id: ActiveTab) => {
    setTab(id)
    onTabChange?.(id)
  }

  const tabs = [
    { id: 'tracker' as const, label: 'Tracker', Icon: Timer },
    { id: 'timesheet' as const, label: 'Timesheet', Icon: LayoutGrid },
  ]

  const handleAddEntry = () => {
    const now = new Date().toISOString()
    onEntryCreate?.({
      startedAt: now,
      endedAt: now,
      durationSeconds: 0,
      description: '',
      project: null,
      task: null,
      isBillable: false,
      hourlyRate: null,
    })
  }

  return (
    <div
      className="flex flex-col min-h-full bg-slate-50 dark:bg-slate-950"
      style={{ fontFamily: 'Inter, sans-serif' }}
    >
      {/* Section header */}
      <div className="px-6 pt-6">
        <div className="flex items-start justify-between mb-6">
          <div>
            <h1
              className="text-2xl font-bold text-slate-900 dark:text-white leading-tight"
              style={{ fontFamily: "'Space Grotesk', sans-serif" }}
            >
              Time Tracker
            </h1>
            <p className="text-sm text-slate-500 dark:text-slate-400 mt-0.5">
              {new Date().toLocaleDateString('en-US', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' })}
            </p>
          </div>
          {tab === 'tracker' && (
            <button
              onClick={handleAddEntry}
              className="flex items-center gap-1.5 px-3 py-2 text-sm font-medium text-slate-600 dark:text-slate-300 hover:text-slate-900 dark:hover:text-white hover:bg-slate-200 dark:hover:bg-slate-800 rounded-lg transition-colors"
            >
              <Plus className="w-4 h-4" strokeWidth={2.25} />
              Add manual entry
            </button>
          )}
        </div>

        {/* Tab strip */}
        <div className="flex gap-0.5 border-b border-slate-200 dark:border-slate-800">
          {tabs.map(({ id, label, Icon }) => (
            <button
              key={id}
              onClick={() => handleTabChange(id)}
              className={[
                'flex items-center gap-1.5 px-4 py-2.5 text-sm font-medium transition-all border-b-2 -mb-px',
                tab === id
                  ? 'border-violet-600 dark:border-violet-400 text-violet-700 dark:text-violet-400'
                  : 'border-transparent text-slate-500 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-200',
              ].join(' ')}
            >
              <Icon
                className="w-[15px] h-[15px]"
                strokeWidth={tab === id ? 2.25 : 1.75}
              />
              {label}
            </button>
          ))}
        </div>
      </div>

      {/* Content area */}
      {tab === 'tracker' ? (
        <div className="flex flex-col lg:flex-row flex-1 gap-5 p-6">
          {/* Main column: timer + timeline */}
          <div className="flex flex-col gap-4 flex-1 min-w-0">
            <TimerPanel
              activeTimer={activeTimer}
              projects={projects}
              onStart={onTimerStart}
              onStop={onTimerStop}
              onUpdate={onTimerUpdate}
            />
            <ActivityTimeline
              entries={timeEntries}
              gaps={gapSuggestions}
              projects={projects}
              onEntryUpdate={onEntryUpdate}
              onEntryDelete={onEntryDelete}
              onGapLog={onGapLog}
              onGapDismiss={onGapDismiss}
            />
          </div>

          {/* Insights sidebar */}
          <div className="lg:w-60 xl:w-64 shrink-0">
            <InsightsSidebar summary={insightsSummary} />
          </div>
        </div>
      ) : (
        <div className="p-6 flex-1">
          <TimesheetView week={timesheetWeek} onCellUpdate={onTimesheetCellUpdate} />
        </div>
      )}
    </div>
  )
}
