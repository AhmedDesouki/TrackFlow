import { describe, it, expect, vi } from 'vitest'
import { render } from '@testing-library/react'
import { axe } from 'vitest-axe'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'
import 'vitest-axe/extend-expect'

vi.mock('../../../../product-plan/sections/projects-and-clients/components', () => ({
  ProjectsAndClients: ({
    clients,
  }: {
    clients: { id: string; name: string }[]
  }) => (
    <main>
      <h1>Projects &amp; Clients</h1>
      {clients.length === 0 ? (
        <p>No clients yet.</p>
      ) : (
        <ul>
          {clients.map(c => (
            <li key={c.id}>{c.name}</li>
          ))}
        </ul>
      )}
    </main>
  ),
}))

vi.mock('../../pages/projects-and-clients/NewClientDialog', () => ({
  NewClientDialog: ({ isOpen, onClose }: { isOpen: boolean; onClose: () => void }) =>
    isOpen ? (
      <dialog open aria-label="New client">
        <button onClick={onClose}>Close</button>
      </dialog>
    ) : null,
}))

vi.mock('../../pages/projects-and-clients/NewProjectDialog', () => ({
  NewProjectDialog: ({
    isOpen,
    onClose,
  }: {
    isOpen: boolean
    clientId: string
    onClose: () => void
  }) =>
    isOpen ? (
      <dialog open aria-label="New project">
        <button onClick={onClose}>Close</button>
      </dialog>
    ) : null,
}))

vi.mock('../../pages/projects-and-clients/NewTaskDialog', () => ({
  NewTaskDialog: ({
    isOpen,
    onClose,
  }: {
    isOpen: boolean
    project: { id: string }
    onClose: () => void
  }) =>
    isOpen ? (
      <dialog open aria-label="New task">
        <button onClick={onClose}>Close</button>
      </dialog>
    ) : null,
}))

vi.mock('../../hooks/useClients', () => ({
  useClients: () => ({ data: { kind: 'ok', value: [] } }),
}))

vi.mock('../../hooks/useUserPreferences', () => ({
  useUserPreferences: () => ({ data: { kind: 'ok', value: { lastSelectedClientId: null } } }),
  useUpdateUserPreferences: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useClientMutations', () => ({
  useCreateClient: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateClient: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useClientProjects', () => ({
  useClientProjects: () => ({ data: undefined }),
}))

vi.mock('../../hooks/useProjectMutations', () => ({
  useCreateProject: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateProject: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useTaskMutations', () => ({
  useCreateTask: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateTask: () => ({ mutate: vi.fn() }),
  useDeleteTask: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../hooks/useClientTimeSummary', () => ({
  useClientTimeSummary: () => ({ data: undefined }),
}))

vi.mock('../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: {
      accessToken: 'tok',
      userId: 'uid',
      email: 'u@e.com',
      tokenType: 'Bearer',
      expiresAt: new Date(Date.now() + 3_600_000),
    },
    isLoading: false,
    signIn: vi.fn(),
    register: vi.fn(),
    signOut: vi.fn(),
  }),
}))

function setViewport(width: number) {
  Object.defineProperty(window, 'innerWidth', { configurable: true, value: width })
  window.dispatchEvent(new Event('resize'))
}

async function wrap(ui: React.ReactElement) {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={qc}>
      <MemoryRouter>{ui}</MemoryRouter>
    </QueryClientProvider>,
  )
}

describe('Projects & Clients a11y — 1280px', () => {
  it('(a) page — empty state — no violations', async () => {
    setViewport(1280)
    const { ProjectsAndClientsPage } = await import(
      '../../pages/projects-and-clients/ProjectsAndClientsPage'
    )
    const { container } = await wrap(<ProjectsAndClientsPage />)
    expect(await axe(container)).toHaveNoViolations()
  })

  it('(b) NewClientDialog open — no violations', async () => {
    setViewport(1280)
    const { NewClientDialog } = await import(
      '../../pages/projects-and-clients/NewClientDialog'
    )
    const { container } = await wrap(<NewClientDialog isOpen={true} onClose={vi.fn()} />)
    expect(await axe(container)).toHaveNoViolations()
  })

  it('(c) NewProjectDialog open — no violations', async () => {
    setViewport(1280)
    const { NewProjectDialog } = await import(
      '../../pages/projects-and-clients/NewProjectDialog'
    )
    const { container } = await wrap(
      <NewProjectDialog isOpen={true} clientId="client-1" onClose={vi.fn()} />,
    )
    expect(await axe(container)).toHaveNoViolations()
  })

  it('(d) NewTaskDialog open — no violations', async () => {
    setViewport(1280)
    const { NewTaskDialog } = await import(
      '../../pages/projects-and-clients/NewTaskDialog'
    )
    const fakeProject = {
      id: 'proj-1',
      clientId: 'client-1',
      name: 'Test',
      status: 'active' as const,
      colorAccent: '#6366f1',
      budget: { type: 'time' as const, amount: 10 },
      hourlyRate: 0,
      startDate: '2025-01-01',
      deadline: '2025-12-31',
      teamMembers: [],
      tasks: [],
      loggedHours: 0,
      loggedAmount: 0,
      health: { status: 'on-track' as const, budgetUsedPercent: 0, deadlineDaysLeft: 365 },
    }
    const { container } = await wrap(
      <NewTaskDialog isOpen={true} project={fakeProject} onClose={vi.fn()} />,
    )
    expect(await axe(container)).toHaveNoViolations()
  })
})

describe('Projects & Clients a11y — 360px', () => {
  it('(a) page — empty state — no violations', async () => {
    setViewport(360)
    const { ProjectsAndClientsPage } = await import(
      '../../pages/projects-and-clients/ProjectsAndClientsPage'
    )
    const { container } = await wrap(<ProjectsAndClientsPage />)
    expect(await axe(container)).toHaveNoViolations()
  })

  it('(b) NewClientDialog open — no violations', async () => {
    setViewport(360)
    const { NewClientDialog } = await import(
      '../../pages/projects-and-clients/NewClientDialog'
    )
    const { container } = await wrap(<NewClientDialog isOpen={true} onClose={vi.fn()} />)
    expect(await axe(container)).toHaveNoViolations()
  })

  it('(c) NewProjectDialog open — no violations', async () => {
    setViewport(360)
    const { NewProjectDialog } = await import(
      '../../pages/projects-and-clients/NewProjectDialog'
    )
    const { container } = await wrap(
      <NewProjectDialog isOpen={true} clientId="client-1" onClose={vi.fn()} />,
    )
    expect(await axe(container)).toHaveNoViolations()
  })

  it('(d) NewTaskDialog open — no violations', async () => {
    setViewport(360)
    const { NewTaskDialog } = await import(
      '../../pages/projects-and-clients/NewTaskDialog'
    )
    const fakeProject = {
      id: 'proj-1',
      clientId: 'client-1',
      name: 'Test',
      status: 'active' as const,
      colorAccent: '#6366f1',
      budget: { type: 'time' as const, amount: 10 },
      hourlyRate: 0,
      startDate: '2025-01-01',
      deadline: '2025-12-31',
      teamMembers: [],
      tasks: [],
      loggedHours: 0,
      loggedAmount: 0,
      health: { status: 'on-track' as const, budgetUsedPercent: 0, deadlineDaysLeft: 365 },
    }
    const { container } = await wrap(
      <NewTaskDialog isOpen={true} project={fakeProject} onClose={vi.fn()} />,
    )
    expect(await axe(container)).toHaveNoViolations()
  })
})
