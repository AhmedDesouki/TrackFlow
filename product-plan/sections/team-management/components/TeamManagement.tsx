import { useState } from 'react'
import { Search, UserPlus, Users, Clock, Coffee, Calendar, CheckCircle, XCircle } from 'lucide-react'
import type { TeamManagementProps, TeamMember, TimeOffRequest } from '../types'
import { MemberDetailPanel } from './MemberDetailPanel'

const AVATAR_COLORS: Record<string, string> = {
  violet: 'bg-violet-500', blue: 'bg-blue-500', emerald: 'bg-emerald-500',
  amber: 'bg-amber-500', red: 'bg-red-500', slate: 'bg-slate-500',
}

const PROJECT_CHIP_COLORS: Record<string, string> = {
  violet: 'bg-violet-100 text-violet-700 dark:bg-violet-900/30 dark:text-violet-300',
  blue:   'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-300',
  emerald:'bg-emerald-100 text-emerald-700 dark:bg-emerald-900/30 dark:text-emerald-300',
  amber:  'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-300',
  red:    'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-300',
  slate:  'bg-slate-100 text-slate-600 dark:bg-slate-800 dark:text-slate-400',
}

const EMPLOYMENT_BADGES: Record<string, string> = {
  'full-time':  'bg-blue-50 text-blue-700 dark:bg-blue-950/40 dark:text-blue-400',
  'part-time':  'bg-amber-50 text-amber-700 dark:bg-amber-950/40 dark:text-amber-400',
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

type MainView = 'members' | 'time-off'

export function TeamManagement({
  teamSummary,
  members,
  timeOffRequests,
  onApproveTimeOff,
  onDenyTimeOff,
  onViewMember,
  onInviteMember,
}: TeamManagementProps) {
  const [activeView, setActiveView] = useState<MainView>('members')
  const [searchQuery, setSearchQuery] = useState('')
  const [selectedMemberId, setSelectedMemberId] = useState<string | null>(members[0]?.id ?? null)

  const selectedMember = members.find(m => m.id === selectedMemberId) ?? null
  const pendingCount = timeOffRequests.filter(r => r.status === 'pending').length

  const isIdle = (m: TeamMember) => m.weeklyLoggedHours / m.weeklyTargetHours < 0.5

  const filteredMembers = members.filter(m =>
    m.name.toLowerCase().includes(searchQuery.toLowerCase()) ||
    m.role.toLowerCase().includes(searchQuery.toLowerCase())
  )

  const sortedRequests = [...timeOffRequests].sort((a, b) => {
    if (a.status === 'pending' && b.status !== 'pending') return -1
    if (b.status === 'pending' && a.status !== 'pending') return 1
    return a.startDate.localeCompare(b.startDate)
  })

  return (
    <div className="min-h-full bg-slate-50 dark:bg-slate-950">

      {/* Overview strip */}
      <div className="px-4 sm:px-6 pt-5 pb-4">
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-3">
          <SummaryCard
            icon={<Users className="w-4 h-4" />}
            label="Total Members"
            value={String(teamSummary.totalMembers)}
            accent="violet"
          />
          <SummaryCard
            icon={<Clock className="w-4 h-4" />}
            label="Active Today"
            value={String(teamSummary.activeToday)}
            accent="emerald"
          />
          <SummaryCard
            icon={<Coffee className="w-4 h-4" />}
            label="Idle This Week"
            value={String(teamSummary.idleCount)}
            accent="amber"
          />
          <SummaryCard
            icon={<Calendar className="w-4 h-4" />}
            label="Pending Time-Off"
            value={String(teamSummary.pendingTimeOffCount)}
            accent="blue"
          />
        </div>
      </div>

      {/* Content area */}
      <div className="px-4 sm:px-6 pb-6 flex gap-4 items-start">

        {/* Left panel */}
        <div className={`flex-1 min-w-0 ${selectedMember ? 'hidden lg:block' : ''}`}>

          {/* Toolbar */}
          <div className="flex items-center gap-2 mb-4 flex-wrap">
            <div className="relative flex-1 min-w-40">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" strokeWidth={2} />
              <input
                type="text"
                placeholder="Search members…"
                value={searchQuery}
                onChange={e => { setSearchQuery(e.target.value); setActiveView('members') }}
                className="w-full pl-8 pr-3 py-2 text-sm bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-700 rounded-lg text-slate-700 dark:text-slate-300 placeholder:text-slate-400 focus:outline-none focus:border-violet-400 dark:focus:border-violet-500 transition-colors"
              />
            </div>

            {/* View toggle */}
            <div className="flex items-center rounded-lg border border-slate-200 dark:border-slate-700 overflow-hidden">
              {(['members', 'time-off'] as const).map(view => (
                <button
                  key={view}
                  onClick={() => { setActiveView(view); setSelectedMemberId(null) }}
                  className={`flex items-center gap-1.5 px-3 py-2 text-sm font-medium transition-colors ${
                    activeView === view
                      ? 'bg-violet-600 text-white'
                      : 'bg-white dark:bg-slate-900 text-slate-500 dark:text-slate-400 hover:bg-slate-50 dark:hover:bg-slate-800'
                  }`}
                >
                  {view === 'members' ? 'Members' : (
                    <span className="flex items-center gap-1">
                      Time-Off
                      {pendingCount > 0 && (
                        <span className={`text-[10px] px-1.5 py-0.5 rounded-full font-bold ${
                          activeView === 'time-off'
                            ? 'bg-white/25 text-white'
                            : 'bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400'
                        }`}>
                          {pendingCount}
                        </span>
                      )}
                    </span>
                  )}
                </button>
              ))}
            </div>

            <button
              onClick={onInviteMember}
              className="flex items-center gap-1.5 px-3.5 py-2 bg-violet-600 hover:bg-violet-500 text-white text-sm font-semibold rounded-lg transition-colors shadow-sm shadow-violet-900/20 shrink-0"
            >
              <UserPlus className="w-3.5 h-3.5" strokeWidth={2} />
              Invite
            </button>
          </div>

          {/* Members list */}
          {activeView === 'members' && (
            <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-100 dark:border-slate-800 overflow-hidden">
              {filteredMembers.length === 0 ? (
                <div className="py-12 text-center">
                  <p className="text-sm text-slate-400 dark:text-slate-500">No members found.</p>
                </div>
              ) : (
                <div className="divide-y divide-slate-50 dark:divide-slate-800/60">
                  {filteredMembers.map(member => {
                    const idle = isIdle(member)
                    const hoursPercent = Math.min((member.weeklyLoggedHours / member.weeklyTargetHours) * 100, 100)
                    const isSelected = member.id === selectedMemberId
                    const visibleProjects = member.projects.slice(0, 3)
                    const extraProjects = member.projects.length - 3

                    return (
                      <button
                        key={member.id}
                        onClick={() => setSelectedMemberId(isSelected ? null : member.id)}
                        className={`w-full text-left px-4 py-3.5 hover:bg-slate-50 dark:hover:bg-slate-800/40 transition-colors group ${
                          isSelected
                            ? 'bg-violet-50 dark:bg-violet-950/20 border-l-2 border-l-violet-500'
                            : 'border-l-2 border-l-transparent'
                        }`}
                      >
                        <div className="flex items-center gap-3">
                          {/* Avatar with active timer dot */}
                          <div className="relative shrink-0">
                            <div className={`w-9 h-9 rounded-full flex items-center justify-center ${AVATAR_COLORS[member.avatarColor] ?? 'bg-slate-400'}`}>
                              <span className="text-xs font-bold text-white">{member.avatarInitials}</span>
                            </div>
                            {member.hasActiveTimer && (
                              <span
                                className="absolute -bottom-0.5 -right-0.5 w-3 h-3 rounded-full bg-emerald-500 border-2 border-white dark:border-slate-900"
                                style={{ animation: 'pulse-dot 2s ease-in-out infinite' }}
                              />
                            )}
                          </div>

                          {/* Name + role */}
                          <div className="flex-1 min-w-0">
                            <div className="flex items-center gap-2">
                              <p
                                className="text-sm font-semibold text-slate-900 dark:text-white truncate"
                                style={{ fontFamily: "'Space Grotesk', sans-serif" }}
                              >
                                {member.name}
                              </p>
                              {idle && (
                                <span className="text-[10px] font-bold px-1.5 py-0.5 rounded-full bg-amber-100 text-amber-700 dark:bg-amber-900/30 dark:text-amber-400 uppercase tracking-wide shrink-0">
                                  Idle
                                </span>
                              )}
                            </div>
                            <div className="flex items-center gap-1.5 mt-0.5">
                              <span className="text-xs text-slate-500 dark:text-slate-400 truncate">{member.role}</span>
                              <span className="text-slate-200 dark:text-slate-700 shrink-0">·</span>
                              <span className={`text-[10px] font-semibold px-1.5 py-0.5 rounded-full shrink-0 ${EMPLOYMENT_BADGES[member.employmentType]}`}>
                                {member.employmentType === 'full-time' ? 'FT' : member.employmentType === 'part-time' ? 'PT' : 'Contractor'}
                              </span>
                            </div>
                          </div>

                          {/* Hours bar */}
                          <div className="hidden sm:block w-24 shrink-0">
                            <div className="flex items-center justify-between mb-1">
                              <span
                                className="text-[10px] text-slate-500 dark:text-slate-400 tabular-nums"
                                style={{ fontFamily: "'JetBrains Mono', monospace" }}
                              >
                                {member.weeklyLoggedHours}h
                              </span>
                              <span className="text-[10px] text-slate-300 dark:text-slate-600 tabular-nums">
                                /{member.weeklyTargetHours}h
                              </span>
                            </div>
                            <div className="h-1.5 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
                              <div
                                className={`h-full rounded-full transition-all ${idle ? 'bg-amber-400' : 'bg-violet-500'}`}
                                style={{ width: `${hoursPercent}%` }}
                              />
                            </div>
                          </div>

                          {/* Project chips */}
                          <div className="hidden md:flex items-center gap-1 shrink-0 max-w-[180px]">
                            {visibleProjects.map(p => (
                              <span
                                key={p.id}
                                className={`text-[10px] font-medium px-1.5 py-0.5 rounded-md max-w-[60px] truncate ${PROJECT_CHIP_COLORS[p.colorAccent] ?? 'bg-slate-100 text-slate-600'}`}
                              >
                                {p.name.split(' ')[0]}
                              </span>
                            ))}
                            {extraProjects > 0 && (
                              <span className="text-[10px] font-medium px-1.5 py-0.5 rounded-md bg-slate-100 dark:bg-slate-800 text-slate-500 dark:text-slate-400 shrink-0">
                                +{extraProjects}
                              </span>
                            )}
                          </div>
                        </div>
                      </button>
                    )
                  })}
                </div>
              )}
            </div>
          )}

          {/* Time-off queue */}
          {activeView === 'time-off' && (
            <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-100 dark:border-slate-800 overflow-hidden">
              {sortedRequests.length === 0 ? (
                <div className="py-12 text-center">
                  <Calendar className="w-8 h-8 text-slate-300 dark:text-slate-700 mx-auto mb-2" strokeWidth={1.5} />
                  <p className="text-sm text-slate-400 dark:text-slate-500">No time-off requests.</p>
                </div>
              ) : (
                <div className="divide-y divide-slate-50 dark:divide-slate-800/60">
                  {sortedRequests.map(req => (
                    <div key={req.id} className={`px-4 py-3.5 ${req.status === 'pending' ? 'bg-amber-50/50 dark:bg-amber-950/10' : ''}`}>
                      <div className="flex items-start gap-3">
                        {/* Avatar */}
                        <div className={`w-8 h-8 rounded-full flex items-center justify-center shrink-0 ${AVATAR_COLORS[req.avatarColor] ?? 'bg-slate-400'}`}>
                          <span className="text-[10px] font-bold text-white">{req.avatarInitials}</span>
                        </div>

                        <div className="flex-1 min-w-0">
                          <div className="flex items-start justify-between gap-2">
                            <div>
                              <p className="text-sm font-semibold text-slate-900 dark:text-white">{req.memberName}</p>
                              <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
                                {TIME_OFF_TYPE_LABELS[req.type]} · {req.startDate === req.endDate ? req.startDate : `${req.startDate} – ${req.endDate}`} · {req.days}d
                              </p>
                            </div>
                            <span className={`text-[10px] font-semibold px-2 py-0.5 rounded-full capitalize shrink-0 ${TIME_OFF_STATUS_STYLES[req.status]}`}>
                              {req.status}
                            </span>
                          </div>

                          {req.reason && (
                            <p className="text-[11px] text-slate-400 dark:text-slate-500 italic mt-1.5 leading-relaxed">
                              "{req.reason}"
                            </p>
                          )}

                          {req.status === 'pending' && (
                            <div className="flex gap-3 mt-2.5">
                              <button
                                onClick={() => onApproveTimeOff?.(req.id)}
                                className="flex items-center gap-1 text-xs font-semibold text-emerald-600 dark:text-emerald-400 hover:text-emerald-700 transition-colors"
                              >
                                <CheckCircle className="w-3.5 h-3.5" strokeWidth={2} />
                                Approve
                              </button>
                              <button
                                onClick={() => onDenyTimeOff?.(req.id)}
                                className="flex items-center gap-1 text-xs font-semibold text-red-500 dark:text-red-400 hover:text-red-600 transition-colors"
                              >
                                <XCircle className="w-3.5 h-3.5" strokeWidth={2} />
                                Deny
                              </button>
                            </div>
                          )}
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}
        </div>

        {/* Right: detail panel */}
        {selectedMember && (
          <div className="w-full lg:w-80 xl:w-96 shrink-0">
            <MemberDetailPanel
              member={selectedMember}
              onClose={() => setSelectedMemberId(null)}
              onApproveTimeOff={onApproveTimeOff}
              onDenyTimeOff={onDenyTimeOff}
              onViewMember={onViewMember}
            />
          </div>
        )}
      </div>

      <style>{`
        @keyframes pulse-dot {
          0%, 100% { opacity: 1; transform: scale(1); }
          50% { opacity: 0.5; transform: scale(0.85); }
        }
      `}</style>
    </div>
  )
}

// ─── Summary Card ─────────────────────────────────────────────────────────────

const ACCENT_STYLES: Record<string, { icon: string; value: string }> = {
  violet:  { icon: 'text-violet-600 dark:text-violet-400 bg-violet-500/10',  value: 'text-slate-900 dark:text-white' },
  emerald: { icon: 'text-emerald-600 dark:text-emerald-400 bg-emerald-500/10', value: 'text-slate-900 dark:text-white' },
  amber:   { icon: 'text-amber-600 dark:text-amber-400 bg-amber-500/10',    value: 'text-slate-900 dark:text-white' },
  blue:    { icon: 'text-blue-600 dark:text-blue-400 bg-blue-500/10',       value: 'text-slate-900 dark:text-white' },
}

function SummaryCard({ icon, label, value, accent }: {
  icon: React.ReactNode; label: string; value: string; accent: string
}) {
  const s = ACCENT_STYLES[accent] ?? ACCENT_STYLES.violet
  return (
    <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-100 dark:border-slate-800 p-4 flex items-center gap-3">
      <div className={`w-9 h-9 rounded-xl flex items-center justify-center shrink-0 ${s.icon}`}>
        {icon}
      </div>
      <div>
        <p className="text-xs text-slate-400 dark:text-slate-500">{label}</p>
        <p
          className={`text-2xl font-bold tabular-nums leading-none ${s.value}`}
          style={{ fontFamily: "'Space Grotesk', sans-serif" }}
        >
          {value}
        </p>
      </div>
    </div>
  )
}
