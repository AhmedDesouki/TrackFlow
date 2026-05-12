import { X, Mail, Clock, TrendingUp, DollarSign, Calendar, CheckCircle, XCircle } from 'lucide-react'
import type { TeamMember, TimeOffRequest } from '../types'

const AVATAR_COLORS: Record<string, string> = {
  violet: 'bg-violet-500', blue: 'bg-blue-500', emerald: 'bg-emerald-500',
  amber: 'bg-amber-500', red: 'bg-red-500', slate: 'bg-slate-500',
}

const PROJECT_COLORS: Record<string, { bg: string; dot: string }> = {
  violet: { bg: 'bg-violet-50 dark:bg-violet-950/30', dot: 'bg-violet-500' },
  blue:   { bg: 'bg-blue-50 dark:bg-blue-950/30',   dot: 'bg-blue-500' },
  emerald:{ bg: 'bg-emerald-50 dark:bg-emerald-950/30', dot: 'bg-emerald-500' },
  amber:  { bg: 'bg-amber-50 dark:bg-amber-950/30', dot: 'bg-amber-500' },
  red:    { bg: 'bg-red-50 dark:bg-red-950/30',     dot: 'bg-red-500' },
  slate:  { bg: 'bg-slate-50 dark:bg-slate-800',    dot: 'bg-slate-500' },
}

const EMPLOYMENT_LABEL: Record<string, string> = {
  'full-time': 'Full-time', 'part-time': 'Part-time', 'contractor': 'Contractor',
}

const EMPLOYMENT_BADGE: Record<string, string> = {
  'full-time': 'bg-blue-50 text-blue-700 dark:bg-blue-950/40 dark:text-blue-400',
  'part-time': 'bg-amber-50 text-amber-700 dark:bg-amber-950/40 dark:text-amber-400',
  'contractor': 'bg-slate-100 text-slate-600 dark:bg-slate-800 dark:text-slate-400',
}

const TIME_OFF_TYPE_LABELS: Record<string, string> = {
  vacation: 'Vacation', sick: 'Sick leave', personal: 'Personal', other: 'Other',
}

const TIME_OFF_STATUS_STYLES: Record<TimeOffRequest['status'], string> = {
  pending:  'bg-amber-50 text-amber-700 dark:bg-amber-950/40 dark:text-amber-400',
  approved: 'bg-emerald-50 text-emerald-700 dark:bg-emerald-950/40 dark:text-emerald-400',
  denied:   'bg-red-50 text-red-600 dark:bg-red-950/40 dark:text-red-400',
}

interface MemberDetailPanelProps {
  member: TeamMember
  onClose?: () => void
  onApproveTimeOff?: (requestId: string) => void
  onDenyTimeOff?: (requestId: string) => void
  onViewMember?: (memberId: string) => void
}

export function MemberDetailPanel({
  member,
  onClose,
  onApproveTimeOff,
  onDenyTimeOff,
}: MemberDetailPanelProps) {
  const avatarBg = AVATAR_COLORS[member.avatarColor] ?? 'bg-slate-500'
  const hoursPercent = Math.min((member.weeklyLoggedHours / member.weeklyTargetHours) * 100, 100)
  const hoursRemaining = Math.max(member.weeklyTargetHours - member.weeklyLoggedHours, 0)
  const isIdle = member.weeklyLoggedHours / member.weeklyTargetHours < 0.5
  const billablePct = member.allTimeSummary.totalHours > 0
    ? Math.round((member.allTimeSummary.billableHours / member.allTimeSummary.totalHours) * 100)
    : 0

  return (
    <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-100 dark:border-slate-800 overflow-hidden">
      {/* Header */}
      <div className="relative p-5 border-b border-slate-100 dark:border-slate-800">
        <button
          onClick={onClose}
          className="absolute top-4 right-4 w-7 h-7 flex items-center justify-center rounded-lg text-slate-400 hover:text-slate-600 dark:hover:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
        >
          <X className="w-4 h-4" strokeWidth={2} />
        </button>

        <div className="flex items-center gap-3.5 pr-8">
          <div className={`w-12 h-12 rounded-full flex items-center justify-center shrink-0 ${avatarBg}`}>
            <span className="text-base font-bold text-white">{member.avatarInitials}</span>
          </div>
          <div className="min-w-0">
            <h3
              className="text-base font-bold text-slate-900 dark:text-white leading-tight"
              style={{ fontFamily: "'Space Grotesk', sans-serif" }}
            >
              {member.name}
            </h3>
            <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">{member.role}</p>
            <div className="flex items-center gap-2 mt-1.5">
              <span className={`text-[10px] font-semibold px-1.5 py-0.5 rounded-full capitalize ${EMPLOYMENT_BADGE[member.employmentType]}`}>
                {EMPLOYMENT_LABEL[member.employmentType]}
              </span>
              {isIdle && (
                <span className="text-[10px] font-bold px-1.5 py-0.5 rounded-full bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400 uppercase tracking-wide">
                  Idle
                </span>
              )}
            </div>
          </div>
        </div>

        <div className="flex items-center gap-1.5 mt-3">
          <Mail className="w-3 h-3 text-slate-400" strokeWidth={1.75} />
          <span className="text-xs text-slate-500 dark:text-slate-400">{member.email}</span>
        </div>
      </div>

      {/* Scrollable body */}
      <div className="overflow-y-auto max-h-[calc(100vh-280px)] divide-y divide-slate-50 dark:divide-slate-800/60">

        {/* This Week */}
        <div className="p-5">
          <h4 className="text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider mb-3">
            This Week
          </h4>
          <div className="mb-2">
            <div className="flex items-center justify-between mb-1.5">
              <span className="text-sm font-semibold text-slate-900 dark:text-white tabular-nums"
                style={{ fontFamily: "'JetBrains Mono', monospace" }}>
                {member.weeklyLoggedHours}h
              </span>
              <span className="text-xs text-slate-400 dark:text-slate-500 tabular-nums">
                / {member.weeklyTargetHours}h target
              </span>
            </div>
            <div className="h-2 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
              <div
                className={`h-full rounded-full transition-all ${isIdle ? 'bg-amber-400' : 'bg-violet-500'}`}
                style={{ width: `${hoursPercent}%` }}
              />
            </div>
          </div>
          <p className="text-xs text-slate-400 dark:text-slate-500 mt-1.5">
            {hoursRemaining > 0
              ? `${hoursRemaining}h remaining to hit weekly target`
              : 'Weekly target reached'}
          </p>
          {member.hasActiveTimer && (
            <div className="flex items-center gap-1.5 mt-2">
              <span className="w-2 h-2 rounded-full bg-emerald-500" style={{ animation: 'pulse-dot 2s ease-in-out infinite' }} />
              <span className="text-xs text-emerald-600 dark:text-emerald-400 font-medium">Timer running now</span>
            </div>
          )}
        </div>

        {/* Projects */}
        <div className="p-5">
          <h4 className="text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider mb-3">
            Active Projects ({member.projects.length})
          </h4>
          {member.projects.length === 0 ? (
            <p className="text-xs text-slate-400 dark:text-slate-500 italic">No active project assignments.</p>
          ) : (
            <div className="space-y-2">
              {member.projects.map(project => {
                const colors = PROJECT_COLORS[project.colorAccent] ?? PROJECT_COLORS.slate
                return (
                  <div key={project.id} className={`flex items-center gap-2.5 px-3 py-2 rounded-lg ${colors.bg}`}>
                    <span className={`w-2 h-2 rounded-full shrink-0 ${colors.dot}`} />
                    <div className="min-w-0">
                      <p className="text-xs font-semibold text-slate-800 dark:text-slate-200 truncate">{project.name}</p>
                      <p className="text-[10px] text-slate-500 dark:text-slate-400">{project.clientName}</p>
                    </div>
                  </div>
                )
              })}
            </div>
          )}
        </div>

        {/* All-Time */}
        <div className="p-5">
          <h4 className="text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider mb-3">
            All-Time
          </h4>
          <div className="grid grid-cols-3 gap-2">
            <MiniStat icon={<Clock className="w-3 h-3" />} label="Total" value={`${member.allTimeSummary.totalHours}h`} />
            <MiniStat icon={<TrendingUp className="w-3 h-3" />} label="Billable" value={`${billablePct}%`} accent />
            <MiniStat icon={<DollarSign className="w-3 h-3" />} label="Earned" value={`$${(member.allTimeSummary.estimatedEarnings / 1000).toFixed(0)}k`} highlight />
          </div>
        </div>

        {/* Time-Off */}
        <div className="p-5">
          <h4 className="text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider mb-3">
            Time-Off
          </h4>
          {member.timeOffRequests.length === 0 ? (
            <div className="flex items-center gap-2 py-2">
              <Calendar className="w-4 h-4 text-slate-300 dark:text-slate-600" strokeWidth={1.5} />
              <p className="text-xs text-slate-400 dark:text-slate-500">No time-off requests.</p>
            </div>
          ) : (
            <div className="space-y-3">
              {member.timeOffRequests.map(req => (
                <div key={req.id} className="rounded-lg border border-slate-100 dark:border-slate-800 p-3">
                  <div className="flex items-start justify-between gap-2 mb-1.5">
                    <div>
                      <p className="text-xs font-semibold text-slate-800 dark:text-slate-200">
                        {TIME_OFF_TYPE_LABELS[req.type]}
                      </p>
                      <p className="text-[11px] text-slate-400 dark:text-slate-500 mt-0.5">
                        {req.startDate === req.endDate ? req.startDate : `${req.startDate} – ${req.endDate}`}
                        {' · '}{req.days} day{req.days !== 1 ? 's' : ''}
                      </p>
                    </div>
                    <span className={`text-[10px] font-semibold px-1.5 py-0.5 rounded-full capitalize shrink-0 ${TIME_OFF_STATUS_STYLES[req.status]}`}>
                      {req.status}
                    </span>
                  </div>
                  {req.reason && (
                    <p className="text-[11px] text-slate-500 dark:text-slate-400 italic leading-relaxed mb-2">
                      "{req.reason}"
                    </p>
                  )}
                  {req.status === 'pending' && (
                    <div className="flex gap-2 mt-2">
                      <button
                        onClick={() => onApproveTimeOff?.(req.id)}
                        className="flex items-center gap-1 text-[11px] font-semibold text-emerald-600 dark:text-emerald-400 hover:text-emerald-700 dark:hover:text-emerald-300 transition-colors"
                      >
                        <CheckCircle className="w-3 h-3" strokeWidth={2} />
                        Approve
                      </button>
                      <button
                        onClick={() => onDenyTimeOff?.(req.id)}
                        className="flex items-center gap-1 text-[11px] font-semibold text-red-500 dark:text-red-400 hover:text-red-600 dark:hover:text-red-300 transition-colors ml-2"
                      >
                        <XCircle className="w-3 h-3" strokeWidth={2} />
                        Deny
                      </button>
                    </div>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  )
}

function MiniStat({ icon, label, value, accent, highlight }: {
  icon: React.ReactNode; label: string; value: string; accent?: boolean; highlight?: boolean
}) {
  return (
    <div className="bg-slate-50 dark:bg-slate-800/60 rounded-lg p-2.5 text-center">
      <div className={`flex justify-center mb-1 ${accent ? 'text-violet-500' : highlight ? 'text-violet-600 dark:text-violet-400' : 'text-slate-400'}`}>
        {icon}
      </div>
      <p className={`text-sm font-bold tabular-nums leading-none ${highlight ? 'text-violet-700 dark:text-violet-400' : 'text-slate-900 dark:text-white'}`}
        style={{ fontFamily: "'Space Grotesk', sans-serif" }}>
        {value}
      </p>
      <p className="text-[10px] text-slate-400 dark:text-slate-500 mt-0.5">{label}</p>
    </div>
  )
}
