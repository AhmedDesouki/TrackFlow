import { Briefcase, Clock, ExternalLink, Mail, Phone, Globe, Plus } from 'lucide-react'
import type { Client, ProjectsAndClientsProps } from '../types'
import { ProjectCard } from './ProjectCard'

type DetailTab = 'overview' | 'projects' | 'time-logged'

interface ClientDetailProps {
  client: Client
  activeTab: DetailTab
  onTabChange: (tab: DetailTab) => void
  onUpdateClient?: ProjectsAndClientsProps['onUpdateClient']
  onCreateProject?: ProjectsAndClientsProps['onCreateProject']
  onUpdateProject?: ProjectsAndClientsProps['onUpdateProject']
  onUpdateProjectStatus?: ProjectsAndClientsProps['onUpdateProjectStatus']
  onCreateTask?: ProjectsAndClientsProps['onCreateTask']
  onUpdateTask?: ProjectsAndClientsProps['onUpdateTask']
}

const AVATAR_COLORS: Record<string, string> = {
  blue: 'bg-blue-500', violet: 'bg-violet-500', green: 'bg-green-600',
  amber: 'bg-amber-500', emerald: 'bg-emerald-500', red: 'bg-red-500',
  orange: 'bg-orange-500', pink: 'bg-pink-500', slate: 'bg-slate-500',
}

const TABS: { id: DetailTab; label: string }[] = [
  { id: 'overview', label: 'Overview' },
  { id: 'projects', label: 'Projects' },
  { id: 'time-logged', label: 'Time Logged' },
]

export function ClientDetail({
  client,
  activeTab,
  onTabChange,
  onCreateProject,
  onUpdateProjectStatus,
  onCreateTask,
  onUpdateTask,
}: ClientDetailProps) {
  const avatarBg = AVATAR_COLORS[client.avatarColor] ?? 'bg-slate-500'

  return (
    <div className="flex flex-col h-full">
      {/* Client header */}
      <div className="px-6 pt-5 pb-0 bg-white dark:bg-slate-900 border-b border-slate-200 dark:border-slate-800">
        <div className="flex items-center gap-3.5 mb-4">
          <div className={`w-11 h-11 rounded-xl flex items-center justify-center shrink-0 ${avatarBg}`}>
            <span className="text-base font-bold text-white">{client.name.charAt(0)}</span>
          </div>
          <div className="flex-1 min-w-0">
            <h2
              className="text-xl font-bold text-slate-900 dark:text-white leading-tight truncate"
              style={{ fontFamily: "'Space Grotesk', sans-serif" }}
            >
              {client.name}
            </h2>
            <p className="text-sm text-slate-500 dark:text-slate-400">{client.industry}</p>
          </div>
          {client.website && (
            <a
              href="#"
              onClick={e => e.preventDefault()}
              className="flex items-center gap-1 text-xs text-slate-400 hover:text-violet-600 dark:hover:text-violet-400 transition-colors shrink-0"
            >
              <ExternalLink className="w-3 h-3" strokeWidth={1.75} />
              {client.website}
            </a>
          )}
        </div>

        {/* Tab strip */}
        <div className="flex">
          {TABS.map(tab => (
            <button
              key={tab.id}
              onClick={() => onTabChange(tab.id)}
              className={[
                'px-4 py-2.5 text-sm font-medium border-b-2 -mb-px transition-all',
                activeTab === tab.id
                  ? 'border-violet-600 dark:border-violet-400 text-violet-700 dark:text-violet-400'
                  : 'border-transparent text-slate-500 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-200',
              ].join(' ')}
            >
              {tab.label}
              {tab.id === 'projects' && client.projects.length > 0 && (
                <span className={`ml-1.5 px-1.5 py-0.5 rounded-full text-xs ${
                  activeTab === 'projects'
                    ? 'bg-violet-100 text-violet-700 dark:bg-violet-950/50 dark:text-violet-300'
                    : 'bg-slate-100 text-slate-500 dark:bg-slate-800 dark:text-slate-400'
                }`}>
                  {client.projects.length}
                </span>
              )}
            </button>
          ))}
        </div>
      </div>

      {/* Tab content */}
      <div className="flex-1 overflow-y-auto bg-slate-50 dark:bg-slate-950">
        {activeTab === 'overview' && <OverviewTab client={client} />}
        {activeTab === 'projects' && (
          <ProjectsTab
            client={client}
            onCreateProject={onCreateProject}
            onUpdateProjectStatus={onUpdateProjectStatus}
            onCreateTask={onCreateTask}
            onUpdateTask={onUpdateTask}
          />
        )}
        {activeTab === 'time-logged' && <TimeLoggedTab client={client} />}
      </div>
    </div>
  )
}

function OverviewTab({ client }: { client: Client }) {
  const activeProjects = client.projects.filter(p => p.status === 'active').length

  return (
    <div className="p-6 space-y-5">
      <div className="grid grid-cols-3 gap-3">
        <StatCard label="Projects" value={String(client.projects.length)} sub={`${activeProjects} active`} />
        <StatCard
          label="Hours Logged"
          value={`${client.timeSummary.totalHours}h`}
          sub={`${client.timeSummary.billableHours}h billable`}
        />
        <StatCard
          label="Total Earned"
          value={`$${client.timeSummary.totalAmount.toLocaleString()}`}
          sub="all time"
          highlight
        />
      </div>

      <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-4">
        <h3 className="text-sm font-semibold text-slate-900 dark:text-white mb-3">Contact</h3>
        <div className="space-y-2.5">
          <ContactRow icon={<Mail className="w-3.5 h-3.5" strokeWidth={1.75} />} value={client.email} placeholder="Add email" />
          <ContactRow icon={<Phone className="w-3.5 h-3.5" strokeWidth={1.75} />} value={client.phone} placeholder="Add phone" />
          <ContactRow icon={<Globe className="w-3.5 h-3.5" strokeWidth={1.75} />} value={client.website} placeholder="Add website" />
        </div>
      </div>

      <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-4">
        <h3 className="text-sm font-semibold text-slate-900 dark:text-white mb-2">Notes</h3>
        {client.notes ? (
          <p className="text-sm text-slate-600 dark:text-slate-400 leading-relaxed">{client.notes}</p>
        ) : (
          <p className="text-sm text-slate-300 dark:text-slate-600 italic">No notes added.</p>
        )}
      </div>
    </div>
  )
}

function StatCard({ label, value, sub, highlight }: { label: string; value: string; sub: string; highlight?: boolean }) {
  return (
    <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 p-4">
      <p className="text-xs font-medium text-slate-500 dark:text-slate-400">{label}</p>
      <p
        className={`text-2xl font-bold mt-1 tabular-nums ${highlight ? 'text-violet-700 dark:text-violet-400' : 'text-slate-900 dark:text-white'}`}
        style={{ fontFamily: "'Space Grotesk', sans-serif" }}
      >
        {value}
      </p>
      <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5">{sub}</p>
    </div>
  )
}

function ContactRow({ icon, value, placeholder }: { icon: React.ReactNode; value: string | null; placeholder: string }) {
  return (
    <div className="flex items-center gap-2.5">
      <span className="text-slate-400 dark:text-slate-500 shrink-0">{icon}</span>
      {value
        ? <span className="text-sm text-slate-700 dark:text-slate-300">{value}</span>
        : <span className="text-sm text-slate-300 dark:text-slate-600">{placeholder}</span>
      }
    </div>
  )
}

function ProjectsTab({
  client,
  onCreateProject,
  onUpdateProjectStatus,
  onCreateTask,
  onUpdateTask,
}: {
  client: Client
  onCreateProject?: ClientDetailProps['onCreateProject']
  onUpdateProjectStatus?: ClientDetailProps['onUpdateProjectStatus']
  onCreateTask?: ClientDetailProps['onCreateTask']
  onUpdateTask?: ClientDetailProps['onUpdateTask']
}) {
  const handleCreate = () =>
    onCreateProject?.(client.id, {
      clientId: client.id,
      name: '',
      description: '',
      status: 'active',
      budget: { type: 'money', amount: 0 },
      hourlyRate: 0,
      startDate: new Date().toISOString().split('T')[0],
      deadline: '',
      teamMembers: [],
    })

  if (client.projects.length === 0) {
    return (
      <div className="flex flex-col items-center justify-center py-20 text-center px-8">
        <div className="w-12 h-12 rounded-xl bg-slate-100 dark:bg-slate-800 flex items-center justify-center mb-3">
          <Briefcase className="w-5 h-5 text-slate-400 dark:text-slate-500" strokeWidth={1.5} />
        </div>
        <h4 className="text-sm font-semibold text-slate-900 dark:text-white mb-1">No projects yet</h4>
        <p className="text-sm text-slate-400 dark:text-slate-500 mb-4 max-w-xs">
          Add a project to start tracking time and budget for this client.
        </p>
        <button
          onClick={handleCreate}
          className="flex items-center gap-1.5 px-4 py-2 text-sm font-medium text-white bg-violet-600 hover:bg-violet-700 rounded-lg transition-colors"
        >
          <Plus className="w-4 h-4" strokeWidth={2.25} />
          Add project
        </button>
      </div>
    )
  }

  return (
    <div className="p-6">
      <div className="flex items-center justify-between mb-4">
        <p className="text-xs font-medium text-slate-500 dark:text-slate-400">
          {client.projects.length} project{client.projects.length !== 1 ? 's' : ''}
        </p>
        <button
          onClick={handleCreate}
          className="flex items-center gap-1 px-2.5 py-1.5 text-xs font-semibold text-violet-700 dark:text-violet-300 bg-violet-50 dark:bg-violet-950/40 hover:bg-violet-100 dark:hover:bg-violet-950/70 rounded-lg transition-colors"
        >
          <Plus className="w-3.5 h-3.5" strokeWidth={2.5} />
          Add project
        </button>
      </div>
      <div className="space-y-3">
        {client.projects.map(project => (
          <ProjectCard
            key={project.id}
            project={project}
            onUpdateStatus={status => onUpdateProjectStatus?.(project.id, status)}
            onCreateTask={task => onCreateTask?.(project.id, task)}
            onUpdateTask={onUpdateTask}
          />
        ))}
      </div>
    </div>
  )
}

function TimeLoggedTab({ client }: { client: Client }) {
  const { timeSummary: s } = client
  const billablePct = s.totalHours > 0 ? Math.round((s.billableHours / s.totalHours) * 100) : 0

  return (
    <div className="p-6 space-y-5">
      <div className="grid grid-cols-3 gap-3">
        <StatCard label="Total Hours" value={`${s.totalHours}h`} sub={`${s.nonBillableHours}h non-billable`} />
        <StatCard label="Billable" value={`${billablePct}%`} sub={`${s.billableHours}h of ${s.totalHours}h`} highlight />
        <StatCard label="Earned" value={`$${s.totalAmount.toLocaleString()}`} sub="from billable time" />
      </div>

      {s.byProject.length > 0 ? (
        <div className="bg-white dark:bg-slate-900 rounded-xl border border-slate-200 dark:border-slate-800 overflow-hidden">
          <div className="px-4 py-3 border-b border-slate-100 dark:border-slate-800">
            <h3 className="text-sm font-semibold text-slate-900 dark:text-white">By Project</h3>
          </div>
          <div className="divide-y divide-slate-100 dark:divide-slate-800/60">
            {s.byProject.map(entry => {
              const pct = s.totalHours > 0 ? (entry.hours / s.totalHours) * 100 : 0
              return (
                <div key={entry.projectId} className="px-4 py-3.5">
                  <div className="flex items-center justify-between mb-1.5">
                    <p className="text-sm font-medium text-slate-900 dark:text-white truncate">{entry.projectName}</p>
                    <div className="flex items-center gap-3 shrink-0 ml-3">
                      <span className="text-sm text-slate-500 dark:text-slate-400 tabular-nums">{entry.hours}h</span>
                      <span className="text-sm font-semibold text-slate-900 dark:text-white tabular-nums">
                        ${entry.amount.toLocaleString()}
                      </span>
                    </div>
                  </div>
                  <div className="h-1 bg-slate-100 dark:bg-slate-800 rounded-full overflow-hidden">
                    <div
                      className="h-full bg-violet-500 dark:bg-violet-400 rounded-full transition-all"
                      style={{ width: `${pct}%` }}
                    />
                  </div>
                </div>
              )
            })}
          </div>
        </div>
      ) : (
        <div className="flex flex-col items-center justify-center py-12 text-center">
          <Clock className="w-8 h-8 text-slate-300 dark:text-slate-700 mb-2" strokeWidth={1.5} />
          <p className="text-sm text-slate-400 dark:text-slate-500">No time logged for this client yet.</p>
        </div>
      )}
    </div>
  )
}
