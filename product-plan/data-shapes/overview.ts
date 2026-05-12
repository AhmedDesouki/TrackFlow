/**
 * TrackFlow — Shared UI Data Contracts
 *
 * These are the core entity shapes shared across multiple sections.
 * Each section also has its own types.ts with section-specific interfaces.
 */

// ─── Core Entities ────────────────────────────────────────────────────────────

export interface User {
  id: string
  name: string
  email: string
  avatarUrl?: string
  role: 'owner' | 'admin' | 'member'
  hourlyRate: number
}

export interface Client {
  id: string
  name: string
  industry: string
  avatarInitial: string
  avatarColor: string
  contact: {
    email: string
    phone?: string
    website?: string
    notes?: string
  }
  activeProjectCount: number
  totalProjects: number
  totalHours: number
  totalEarnings: number
}

export interface Project {
  id: string
  clientId: string
  clientName: string
  name: string
  description?: string
  status: 'active' | 'on-hold' | 'completed' | 'archived'
  budget: {
    type: 'money' | 'hours'
    amount: number
  }
  hourlyRate: number
  loggedAmount: number
  loggedHours: number
  deadline: string
  teamMembers: string[]
  colorAccent: string
}

export interface Task {
  id: string
  projectId: string
  name: string
  type: 'category' | 'deliverable'
  status: 'not-started' | 'in-progress' | 'completed'
  billable: boolean
  assignee?: string
  dueDate?: string
  estimatedHours: number
  loggedHours: number
}

export interface TimeEntry {
  id: string
  userId: string
  projectId: string
  projectName: string
  clientName: string
  taskId?: string
  taskName?: string
  description: string
  startTime: string
  endTime: string
  durationSeconds: number
  billable: boolean
  hourlyRate: number
}

export interface Invoice {
  id: string
  invoiceNumber: string
  clientId: string
  clientName: string
  status: 'draft' | 'sent' | 'paid' | 'overdue'
  issueDate: string
  dueDate: string
  paidDate?: string | null
  lineItems: LineItem[]
  subtotal: number
  taxPercent: number
  total: number
  notes?: string
}

export interface LineItem {
  id: string
  description: string
  hours: number
  rate: number
  amount: number
}

// ─── Team ─────────────────────────────────────────────────────────────────────

export interface TeamMember {
  id: string
  name: string
  email: string
  role: string
  avatarInitials: string
  avatarColor: string
  employmentType: 'full-time' | 'part-time' | 'contractor'
  weeklyTargetHours: number
  weeklyLoggedHours: number
  hasActiveTimer: boolean
  projects: MemberProject[]
  allTimeSummary: {
    totalHours: number
    billableHours: number
    estimatedEarnings: number
  }
  timeOffRequests: TimeOffRequest[]
}

export interface MemberProject {
  id: string
  name: string
  clientName: string
  colorAccent: string
}

export interface TimeOffRequest {
  id: string
  memberId: string
  memberName: string
  avatarInitials: string
  avatarColor: string
  type: 'vacation' | 'sick' | 'personal' | 'other'
  startDate: string
  endDate: string
  days: number
  status: 'pending' | 'approved' | 'denied'
  reason?: string
}

// ─── Dashboard ───────────────────────────────────────────────────────────────

export interface ActiveTimer {
  id: string
  projectId: string
  projectName: string
  clientName: string
  taskId?: string
  taskName?: string
  description: string
  startTime: string
  elapsedSeconds: number
  billable: boolean
  hourlyRate: number
}

export interface ActivityEvent {
  id: string
  type: 'timer-start' | 'timer-stop' | 'time-entry' | 'project-status'
  title: string
  description: string
  projectName?: string
  clientName?: string
  timestamp: string
  durationSeconds?: number
  billable?: boolean
  severity?: 'info' | 'warning' | 'success'
}

// ─── Reports ─────────────────────────────────────────────────────────────────

export interface ReportEntry {
  id: string
  date: string
  projectId: string
  projectName: string
  clientName: string
  memberName: string
  description: string
  durationSeconds: number
  billable: boolean
  hourlyRate: number
  amount: number
}
