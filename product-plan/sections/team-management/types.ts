export type EmploymentType = 'full-time' | 'part-time' | 'contractor'
export type TimeOffType = 'vacation' | 'sick' | 'personal' | 'other'
export type TimeOffStatus = 'pending' | 'approved' | 'denied'
export type WorkloadStatus = 'active' | 'idle' | 'off'

export interface TeamSummary {
  totalMembers: number
  activeToday: number
  idleCount: number
  pendingTimeOffCount: number
}

export interface ProjectAssignment {
  id: string
  name: string
  clientName: string
  colorAccent: string // Tailwind color name, e.g. 'violet', 'blue'
}

export interface AllTimeSummary {
  totalHours: number
  billableHours: number
  estimatedEarnings: number
}

export interface TimeOffRequest {
  id: string
  memberId: string
  memberName: string
  avatarInitials: string
  avatarColor: string
  type: TimeOffType
  startDate: string // YYYY-MM-DD
  endDate: string   // YYYY-MM-DD
  days: number
  status: TimeOffStatus
  reason: string
  submittedAt: string // ISO 8601
}

export interface TeamMember {
  id: string
  name: string
  avatarInitials: string
  avatarColor: string // Tailwind color name
  role: string
  employmentType: EmploymentType
  email: string
  weeklyTargetHours: number
  weeklyLoggedHours: number
  hasActiveTimer: boolean
  lastActiveAt: string // ISO 8601
  projects: ProjectAssignment[]
  allTimeSummary: AllTimeSummary
  timeOffRequests: TimeOffRequest[]
}

export interface TeamManagementProps {
  teamSummary: TeamSummary
  members: TeamMember[]
  /** All time-off requests across the team (any status), for the request queue view */
  timeOffRequests: TimeOffRequest[]

  /** Approve a pending time-off request */
  onApproveTimeOff?: (requestId: string) => void
  /** Deny a pending time-off request */
  onDenyTimeOff?: (requestId: string) => void
  /** Open or navigate to a team member's full profile */
  onViewMember?: (memberId: string) => void
  /** Invite a new team member */
  onInviteMember?: () => void
}
