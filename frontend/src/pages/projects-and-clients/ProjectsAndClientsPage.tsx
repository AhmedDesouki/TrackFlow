import { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { ProjectsAndClients } from '../../../../product-plan/sections/projects-and-clients/components'
import type { Client, Project, Task } from '../../../../product-plan/sections/projects-and-clients/types'
import { NewClientDialog } from './NewClientDialog'
import { NewProjectDialog } from './NewProjectDialog'
import { NewTaskDialog } from './NewTaskDialog'
import { useClients } from '../../hooks/useClients'
import { useClientProjects } from '../../hooks/useClientProjects'
import { useUserPreferences, useUpdateUserPreferences } from '../../hooks/useUserPreferences'
import { useUpdateClient } from '../../hooks/useClientMutations'
import { useUpdateProject } from '../../hooks/useProjectMutations'
import { useUpdateTask } from '../../hooks/useTaskMutations'
import { useClientTimeSummary } from '../../hooks/useClientTimeSummary'
import type { ProjectStatus, Project as ApiProject } from '../../api/projectsAndClients/projects'
import type { ClientListItem } from '../../api/projectsAndClients/clients'

// Synthesizes lightweight project entries for clients whose full project list
// hasn't been fetched yet. Only the `id`, `status`, and presence/count matter:
// `ClientListPanel` reads `projects.length` for the "No projects" badge and
// counts `status === 'active'` for the active-project chip. ProjectCard never
// sees these stubs because they belong to non-selected clients, and clicking a
// client immediately triggers `useClientProjects` to load the real data.
function stubProjectsFor(c: ClientListItem): Project[] {
  const active = c.activeProjectCount
  const inactive = Math.max(c.totalProjectCount - active, 0)
  const stubs: Project[] = []
  for (let i = 0; i < active; i++) {
    stubs.push({ id: `__stub_active_${c.id}_${i}`, status: 'active' } as unknown as Project)
  }
  for (let i = 0; i < inactive; i++) {
    stubs.push({ id: `__stub_other_${c.id}_${i}`, status: 'completed' } as unknown as Project)
  }
  return stubs
}

export function ProjectsAndClientsPage() {
  const [clientDialogOpen, setClientDialogOpen] = useState(false)
  const [newProjectClientId, setNewProjectClientId] = useState<string | null>(null)
  const [newTaskProject, setNewTaskProject] = useState<ApiProject | null>(null)

  const [searchParams, setSearchParams] = useSearchParams()
  const showArchived = searchParams.get('showArchived') === '1'

  const { data: clientsResult } = useClients()
  const { data: prefsResult } = useUserPreferences()
  const updatePrefs = useUpdateUserPreferences()
  const updateClient = useUpdateClient()

  const preferredClientId =
    prefsResult?.kind === 'ok' ? prefsResult.value.lastSelectedClientId : null

  const rawClients = clientsResult?.kind === 'ok' ? clientsResult.value : []

  // Determine the selected client: prefer stored preference, fall back to first
  const [selectedClientId, setSelectedClientId] = useState<string | null>(null)
  useEffect(() => {
    if (selectedClientId) return
    const id = preferredClientId ?? rawClients[0]?.id ?? null
    if (id) setSelectedClientId(id)
  }, [preferredClientId, rawClients, selectedClientId])

  const { data: projectsResult } = useClientProjects(selectedClientId, showArchived)
  const projectsForClient: Project[] = useMemo(() => {
    if (projectsResult?.kind !== 'ok') return []
    return projectsResult.value as unknown as Project[]
  }, [projectsResult])

  const updateProject = useUpdateProject(selectedClientId ?? '')
  const updateTask = useUpdateTask(selectedClientId ?? '')
  const { data: timeSummaryResult } = useClientTimeSummary(selectedClientId)
  const timeSummary = timeSummaryResult?.kind === 'ok' ? timeSummaryResult.value : null

  const clients = useMemo<Client[]>(() => {
    const mapped = rawClients.map(c => ({
      id: c.id,
      name: c.name,
      industry: c.industry,
      email: '',
      phone: null,
      website: null,
      notes: '',
      avatarColor: c.avatarColor,
      createdAt: '',
      projects:
        c.id === selectedClientId ? projectsForClient : stubProjectsFor(c),
      timeSummary: c.id === selectedClientId && timeSummary
        ? {
            totalHours: timeSummary.totalHours,
            billableHours: timeSummary.billableHours,
            nonBillableHours: timeSummary.nonBillableHours,
            totalAmount: timeSummary.totalAmount,
            byProject: timeSummary.byProject,
          }
        : { totalHours: 0, billableHours: 0, nonBillableHours: 0, totalAmount: 0, byProject: [] },
    }))

    if (!preferredClientId) return mapped
    const idx = mapped.findIndex(c => c.id === preferredClientId)
    if (idx <= 0) return mapped
    return [mapped[idx], ...mapped.slice(0, idx), ...mapped.slice(idx + 1)]
  }, [rawClients, preferredClientId, selectedClientId, projectsForClient])

  function handleSelectClient(clientId: string) {
    setSelectedClientId(clientId)
    void updatePrefs.mutateAsync({ lastSelectedClientId: clientId })
  }

  function handleCreateClient() {
    setClientDialogOpen(true)
  }

  function handleUpdateClient(
    clientId: string,
    updates: Partial<Pick<Client, 'name' | 'email' | 'phone' | 'website' | 'notes'>>,
  ) {
    updateClient.mutate({ id: clientId, req: updates })
    void updatePrefs.mutateAsync({ lastSelectedClientId: clientId })
    setSelectedClientId(clientId)
  }

  function handleCreateProject(clientId: string) {
    setSelectedClientId(clientId)
    setNewProjectClientId(clientId)
  }

  function handleUpdateProject(
    projectId: string,
    updates: Partial<Pick<Project, 'name' | 'description' | 'budget' | 'hourlyRate' | 'deadline' | 'teamMembers'>>,
  ) {
    updateProject.mutate({ projectId, patch: updates as Parameters<typeof updateProject.mutate>[0]['patch'] })
  }

  function handleUpdateProjectStatus(projectId: string, status: ProjectStatus) {
    updateProject.mutate({ projectId, patch: { status } })
  }

  function handleCreateTask(_projectId: string, stub: Omit<Task, 'id' | 'loggedHours'>) {
    const project = projectsForClient.find(p => p.id === stub.projectId) as ApiProject | undefined
    if (project) setNewTaskProject(project)
  }

  function handleUpdateTask(
    taskId: string,
    updates: Partial<Pick<Task, 'name' | 'status' | 'assignee' | 'billable' | 'estimatedHours' | 'dueDate'>>,
  ) {
    updateTask.mutate({ taskId, patch: updates })
  }

  function toggleShowArchived() {
    setSearchParams(prev => {
      const next = new URLSearchParams(prev)
      if (showArchived) next.delete('showArchived')
      else next.set('showArchived', '1')
      return next
    })
  }

  return (
    <>
      <div className="relative h-full flex flex-col">
        <div className="flex items-center justify-end px-4 py-2 border-b border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-950">
          <button
            type="button"
            onClick={toggleShowArchived}
            className={[
              'px-3 py-1.5 text-xs rounded-lg border transition-colors',
              showArchived
                ? 'border-violet-500 text-violet-700 dark:text-violet-400 bg-violet-50 dark:bg-violet-950/30'
                : 'border-slate-200 dark:border-slate-700 text-slate-600 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-slate-800',
            ].join(' ')}
          >
            {showArchived ? 'Hiding archived' : 'Show archived'}
          </button>
        </div>

        <div className="flex-1 overflow-hidden">
          <ProjectsAndClients
            clients={clients}
            selectedClientId={selectedClientId}
            onSelectClient={handleSelectClient}
            onCreateClient={handleCreateClient}
            onUpdateClient={handleUpdateClient}
            onCreateProject={handleCreateProject}
            onUpdateProject={handleUpdateProject}
            onUpdateProjectStatus={handleUpdateProjectStatus}
            onCreateTask={handleCreateTask}
            onUpdateTask={handleUpdateTask}
          />
        </div>
      </div>

      <NewClientDialog isOpen={clientDialogOpen} onClose={() => setClientDialogOpen(false)} />
      <NewProjectDialog
        isOpen={newProjectClientId !== null}
        clientId={newProjectClientId ?? ''}
        onClose={() => setNewProjectClientId(null)}
      />
      {newTaskProject && (
        <NewTaskDialog
          isOpen
          project={newTaskProject}
          onClose={() => setNewTaskProject(null)}
        />
      )}
    </>
  )
}
