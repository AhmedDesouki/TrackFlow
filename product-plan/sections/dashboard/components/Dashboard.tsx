import { Clock, DollarSign, TrendingUp, BarChart2, Play, FileText, FolderOpen } from 'lucide-react'
import type { DashboardProps } from '../types'
import { TimerCard } from './TimerCard'
import { WeeklyChart } from './WeeklyChart'
import { DashboardProjectCard } from './DashboardProjectCard'
import { ActivityFeed } from './ActivityFeed'

export function Dashboard({
  activeTimer,
  daySummary,
  weekSummary,
  activeProjects,
  recentActivity,
  onTimerStart,
  onTimerStop,
  onLogTime,
  onCreateInvoice,
  onViewProject,
  onViewAllActivity,
}: DashboardProps) {
  const billablePct = daySummary.totalSeconds > 0
    ? Math.round((daySummary.billableSeconds / daySummary.totalSeconds) * 100)
    : 0

  return (
    <div className="min-h-full bg-slate-50 dark:bg-slate-950 p-4 sm:p-6">
      <div className="max-w-7xl mx-auto space-y-4">

        {/* ── Top row: Timer hero + Stats ── */}
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">

          {/* Timer card — spans 1 col on lg (but visually dominant) */}
          <div className="lg:col-span-1">
            <TimerCard
              activeTimer={activeTimer}
              onTimerStart={onTimerStart}
              onTimerStop={onTimerStop}
            />
          </div>

          {/* Stats grid — 2×2 on the right */}
          <div className="lg:col-span-2 grid grid-cols-2 sm:grid-cols-2 gap-4">
            <StatCard
              icon={<Clock className="w-4 h-4" />}
              label="Today's Hours"
              value={fmtHours(daySummary.totalSeconds)}
              sub={`${fmtHours(daySummary.billableSeconds)} billable`}
              accent="violet"
            />
            <StatCard
              icon={<BarChart2 className="w-4 h-4" />}
              label="Weekly Hours"
              value={fmtHours(weekSummary.totalSeconds)}
              sub={`${fmtHours(weekSummary.billableSeconds)} billable`}
              accent="blue"
            />
            <StatCard
              icon={<TrendingUp className="w-4 h-4" />}
              label="Billable %"
              value={`${billablePct}%`}
              sub="of today's time"
              accent="emerald"
            />
            <StatCard
              icon={<DollarSign className="w-4 h-4" />}
              label="Est. Earnings"
              value={`$${daySummary.estimatedEarnings.toLocaleString()}`}
              sub="today"
              accent="amber"
              highlight
            />
          </div>
        </div>

        {/* ── Quick actions ── */}
        <div className="flex flex-wrap gap-2">
          <QuickAction
            icon={<Play className="w-3.5 h-3.5" strokeWidth={0} fill="currentColor" />}
            label={activeTimer ? 'Timer running…' : 'Start timer'}
            onClick={activeTimer ? onTimerStop : onTimerStart}
            primary={!activeTimer}
          />
          <QuickAction
            icon={<Clock className="w-3.5 h-3.5" strokeWidth={2} />}
            label="Log time"
            onClick={onLogTime}
          />
          <QuickAction
            icon={<FileText className="w-3.5 h-3.5" strokeWidth={1.75} />}
            label="Create invoice"
            onClick={onCreateInvoice}
          />
          <QuickAction
            icon={<FolderOpen className="w-3.5 h-3.5" strokeWidth={1.75} />}
            label="View projects"
            onClick={() => onViewProject?.(activeProjects[0]?.id ?? '')}
          />
        </div>

        {/* ── Middle row: Weekly chart + Billable split ── */}
        <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
          <div className="md:col-span-2">
            <WeeklyChart weekSummary={weekSummary} />
          </div>
          <BillableSplitCard
            billableSeconds={daySummary.billableSeconds}
            nonBillableSeconds={daySummary.nonBillableSeconds}
            goalPercent={daySummary.goalPercent}
          />
        </div>

        {/* ── Bottom row: Projects + Activity ── */}
        <div className="grid grid-cols-1 lg:grid-cols-5 gap-4">
          {/* Active projects grid */}
          <div className="lg:col-span-3">
            <div className="flex items-center justify-between mb-3">
              <h2
                className="text-sm font-semibold text-slate-900 dark:text-white"
                style={{ fontFamily: "'Space Grotesk', sans-serif" }}
              >
                Active Projects
              </h2>
              <span className="text-xs text-slate-400 dark:text-slate-500">
                {activeProjects.length} projects
              </span>
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              {activeProjects.map(project => (
                <DashboardProjectCard
                  key={project.id}
                  project={project}
                  onViewProject={onViewProject}
                />
              ))}
            </div>
          </div>

          {/* Activity feed */}
          <div className="lg:col-span-2">
            <ActivityFeed
              events={recentActivity}
              onViewAllActivity={onViewAllActivity}
            />
          </div>
        </div>

      </div>

      <style>{`
        @keyframes fade-up {
          from { opacity: 0; transform: translateY(16px); }
          to   { opacity: 1; transform: translateY(0); }
        }
        .bento-card {
          animation: fade-up 0.4s ease both;
        }
      `}</style>
    </div>
  )
}

// ─── Stat Card ────────────────────────────────────────────────────────────────

type AccentColor = 'violet' | 'blue' | 'emerald' | 'amber'

const ACCENT_STYLES: Record<AccentColor, { iconBg: string; iconColor: string; valueColor: string }> = {
  violet: { iconBg: 'bg-violet-500/10', iconColor: 'text-violet-600 dark:text-violet-400', valueColor: 'text-slate-900 dark:text-white' },
  blue:   { iconBg: 'bg-blue-500/10',   iconColor: 'text-blue-600 dark:text-blue-400',     valueColor: 'text-slate-900 dark:text-white' },
  emerald:{ iconBg: 'bg-emerald-500/10',iconColor: 'text-emerald-600 dark:text-emerald-400',valueColor: 'text-slate-900 dark:text-white' },
  amber:  { iconBg: 'bg-amber-500/10',  iconColor: 'text-amber-600 dark:text-amber-400',   valueColor: 'text-violet-700 dark:text-violet-300' },
}

function StatCard({
  icon, label, value, sub, accent, highlight,
}: {
  icon: React.ReactNode
  label: string
  value: string
  sub: string
  accent: AccentColor
  highlight?: boolean
}) {
  const s = ACCENT_STYLES[accent]
  return (
    <div className="rounded-2xl bg-white dark:bg-slate-900 border border-slate-100 dark:border-slate-800 p-4 flex flex-col gap-3">
      <div className={`w-8 h-8 rounded-xl flex items-center justify-center ${s.iconBg}`}>
        <span className={s.iconColor}>{icon}</span>
      </div>
      <div>
        <p className="text-xs font-medium text-slate-400 dark:text-slate-500 mb-0.5">{label}</p>
        <p
          className={`text-2xl font-bold tabular-nums leading-none ${highlight ? s.valueColor : 'text-slate-900 dark:text-white'}`}
          style={{ fontFamily: "'Space Grotesk', sans-serif" }}
        >
          {value}
        </p>
        <p className="text-xs text-slate-400 dark:text-slate-500 mt-1">{sub}</p>
      </div>
    </div>
  )
}

// ─── Billable Split Card ──────────────────────────────────────────────────────

function BillableSplitCard({
  billableSeconds,
  nonBillableSeconds,
  goalPercent,
}: {
  billableSeconds: number
  nonBillableSeconds: number
  goalPercent: number
}) {
  const total = billableSeconds + nonBillableSeconds
  const billablePct = total > 0 ? Math.round((billableSeconds / total) * 100) : 0
  const nonBillablePct = 100 - billablePct

  return (
    <div className="rounded-2xl bg-white dark:bg-slate-900 border border-slate-100 dark:border-slate-800 p-5">
      <h3
        className="text-sm font-semibold text-slate-900 dark:text-white mb-4"
        style={{ fontFamily: "'Space Grotesk', sans-serif" }}
      >
        Today's Split
      </h3>

      {/* Segmented bar */}
      <div className="h-3 rounded-full overflow-hidden flex mb-4">
        <div
          className="bg-violet-500 transition-all"
          style={{ width: `${billablePct}%` }}
        />
        <div
          className="bg-slate-200 dark:bg-slate-700 transition-all"
          style={{ width: `${nonBillablePct}%` }}
        />
      </div>

      <div className="space-y-2.5">
        <SplitRow label="Billable" pct={billablePct} seconds={billableSeconds} color="bg-violet-500" textColor="text-violet-600 dark:text-violet-400" />
        <SplitRow label="Non-billable" pct={nonBillablePct} seconds={nonBillableSeconds} color="bg-slate-300 dark:bg-slate-600" textColor="text-slate-500 dark:text-slate-400" />
      </div>

      {/* Daily goal */}
      <div className="mt-4 pt-4 border-t border-slate-100 dark:border-slate-800">
        <div className="flex items-center justify-between mb-1.5">
          <span className="text-xs text-slate-400 dark:text-slate-500">Daily goal</span>
          <span className="text-xs font-semibold text-slate-700 dark:text-slate-300">{goalPercent}%</span>
        </div>
        <div className="h-1.5 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
          <div
            className="h-full bg-emerald-500 rounded-full transition-all"
            style={{ width: `${goalPercent}%` }}
          />
        </div>
      </div>
    </div>
  )
}

function SplitRow({ label, pct, seconds, color, textColor }: {
  label: string
  pct: number
  seconds: number
  color: string
  textColor: string
}) {
  return (
    <div className="flex items-center gap-2.5">
      <div className={`w-2.5 h-2.5 rounded-sm shrink-0 ${color}`} />
      <span className="text-xs text-slate-500 dark:text-slate-400 flex-1">{label}</span>
      <span className={`text-xs font-semibold tabular-nums ${textColor}`}>{pct}%</span>
      <span className="text-xs text-slate-400 dark:text-slate-500 tabular-nums w-12 text-right">
        {fmtHours(seconds)}
      </span>
    </div>
  )
}

// ─── Quick Action Button ──────────────────────────────────────────────────────

function QuickAction({ icon, label, onClick, primary }: {
  icon: React.ReactNode
  label: string
  onClick?: () => void
  primary?: boolean
}) {
  return (
    <button
      onClick={onClick}
      className={`flex items-center gap-1.5 px-3.5 py-2 rounded-xl text-xs font-semibold transition-all duration-150 ${
        primary
          ? 'bg-violet-600 hover:bg-violet-500 text-white shadow-sm shadow-violet-900/20'
          : 'bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 text-slate-700 dark:text-slate-300 hover:border-violet-300 dark:hover:border-violet-700 hover:text-violet-700 dark:hover:text-violet-400'
      }`}
    >
      {icon}
      {label}
    </button>
  )
}

// ─── Helpers ─────────────────────────────────────────────────────────────────

function fmtHours(s: number): string {
  const h = s / 3600
  return h % 1 === 0 ? `${h}h` : `${h.toFixed(1)}h`
}
