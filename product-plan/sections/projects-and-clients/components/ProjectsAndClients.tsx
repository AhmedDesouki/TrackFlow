import { useState } from 'react'
import { Users } from 'lucide-react'
import type { ProjectsAndClientsProps } from '../types'
import { ClientListPanel } from './ClientListPanel'
import { ClientDetail } from './ClientDetail'

type DetailTab = 'overview' | 'projects' | 'time-logged'

export function ProjectsAndClients({
  clients,
  selectedClientId: controlledSelectedClientId,
  onSelectClient,
  onCreateClient,
  onUpdateClient,
  onCreateProject,
  onUpdateProject,
  onUpdateProjectStatus,
  onCreateTask,
  onUpdateTask,
}: ProjectsAndClientsProps) {
  const isControlled = controlledSelectedClientId !== undefined
  const [uncontrolledSelectedClientId, setUncontrolledSelectedClientId] = useState<string | null>(
    clients[0]?.id ?? null
  )
  const selectedClientId = isControlled ? controlledSelectedClientId : uncontrolledSelectedClientId
  const [activeTab, setActiveTab] = useState<DetailTab>('projects')
  const [searchQuery, setSearchQuery] = useState('')

  const filteredClients = clients.filter(c =>
    c.name.toLowerCase().includes(searchQuery.toLowerCase()) ||
    c.industry.toLowerCase().includes(searchQuery.toLowerCase())
  )

  const selectedClient = clients.find(c => c.id === selectedClientId) ?? null

  const handleSelectClient = (id: string) => {
    if (!isControlled) setUncontrolledSelectedClientId(id)
    onSelectClient?.(id)
    setActiveTab('projects')
  }

  return (
    <div className="flex h-full" style={{ fontFamily: 'Inter, sans-serif' }}>
      {/* Left: client list */}
      <ClientListPanel
        clients={filteredClients}
        totalCount={clients.length}
        selectedClientId={selectedClientId}
        searchQuery={searchQuery}
        onSearch={setSearchQuery}
        onSelectClient={handleSelectClient}
        onCreateClient={onCreateClient}
      />

      {/* Right: client detail */}
      <div className="flex-1 min-w-0 overflow-hidden flex flex-col">
        {selectedClient ? (
          <ClientDetail
            client={selectedClient}
            activeTab={activeTab}
            onTabChange={setActiveTab}
            onUpdateClient={onUpdateClient}
            onCreateProject={onCreateProject}
            onUpdateProject={onUpdateProject}
            onUpdateProjectStatus={onUpdateProjectStatus}
            onCreateTask={onCreateTask}
            onUpdateTask={onUpdateTask}
          />
        ) : (
          <EmptyDetail />
        )}
      </div>
    </div>
  )
}

function EmptyDetail() {
  return (
    <div className="flex flex-col items-center justify-center h-full text-center p-8 bg-slate-50 dark:bg-slate-950">
      <div className="w-14 h-14 rounded-2xl bg-slate-100 dark:bg-slate-800 flex items-center justify-center mb-4">
        <Users className="w-6 h-6 text-slate-400 dark:text-slate-500" strokeWidth={1.5} />
      </div>
      <h3
        className="text-base font-semibold text-slate-900 dark:text-white mb-1"
        style={{ fontFamily: "'Space Grotesk', sans-serif" }}
      >
        Select a client
      </h3>
      <p className="text-sm text-slate-400 dark:text-slate-500 max-w-xs">
        Choose a client from the list to view their projects, details, and logged time.
      </p>
    </div>
  )
}
