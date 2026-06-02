import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'
import type { ClientTimeSummary } from '../../../api/projectsAndClients/clients'

// Mock the locked component — renders byProject rows or empty state based on timeSummary
vi.mock('../../../../../product-plan/sections/projects-and-clients/components', () => ({
  ProjectsAndClients: ({
    clients,
  }: {
    clients: { id: string; name: string; timeSummary: ClientTimeSummary; projects: unknown[] }[]
  }) => {
    const c = clients[0]
    const s = c?.timeSummary
    if (!s || s.byProject.length === 0) {
      return <p>No time logged for this client yet.</p>
    }
    return (
      <ul data-testid="time-logged-list">
        {s.byProject.map(entry => (
          <li key={entry.projectId} data-testid={`time-row-${entry.projectId}`}>
            <span data-testid={`name-${entry.projectId}`}>{entry.projectName}</span>
            <span data-testid={`hours-${entry.projectId}`}>{entry.hours}</span>
            <span data-testid={`amount-${entry.projectId}`}>{entry.amount}</span>
          </li>
        ))}
      </ul>
    )
  },
}))

vi.mock('../../../pages/projects-and-clients/NewClientDialog', () => ({
  NewClientDialog: () => null,
}))
vi.mock('../../../pages/projects-and-clients/NewProjectDialog', () => ({
  NewProjectDialog: () => null,
}))
vi.mock('../../../pages/projects-and-clients/NewTaskDialog', () => ({
  NewTaskDialog: () => null,
}))

vi.mock('../../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: {
      accessToken: 'tok', userId: 'uid', email: 'u@e.com',
      tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3600_000),
    },
  }),
}))

const mockUseClients = vi.fn()
vi.mock('../../../hooks/useClients', () => ({
  useClients: (...args: unknown[]) => mockUseClients(...args),
}))

const mockUseUserPreferences = vi.fn()
vi.mock('../../../hooks/useUserPreferences', () => ({
  useUserPreferences: (...args: unknown[]) => mockUseUserPreferences(...args),
  useUpdateUserPreferences: () => ({ mutate: vi.fn(), mutateAsync: vi.fn() }),
}))

vi.mock('../../../hooks/useClientMutations', () => ({
  useCreateClient: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateClient: () => ({ mutate: vi.fn() }),
}))

const mockUseClientProjects = vi.fn()
vi.mock('../../../hooks/useClientProjects', () => ({
  useClientProjects: (...args: unknown[]) => mockUseClientProjects(...args),
}))

vi.mock('../../../hooks/useProjectMutations', () => ({
  useCreateProject: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateProject: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../../hooks/useTaskMutations', () => ({
  useCreateTask: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateTask: () => ({ mutate: vi.fn() }),
}))

const mockUseClientTimeSummary = vi.fn()
vi.mock('../../../hooks/useClientTimeSummary', () => ({
  useClientTimeSummary: (...args: unknown[]) => mockUseClientTimeSummary(...args),
}))

function makeClient(id: string, name: string) {
  return { id, name, industry: 'Tech', avatarColor: 'violet', activeProjectCount: 0, totalProjectCount: 0 }
}

function makeTimeSummary(byProject: ClientTimeSummary['byProject']): ClientTimeSummary {
  return {
    totalHours: byProject.reduce((s, p) => s + p.hours, 0),
    billableHours: byProject.reduce((s, p) => s + p.hours, 0),
    nonBillableHours: 0,
    totalAmount: byProject.reduce((s, p) => s + p.amount, 0),
    byProject,
  }
}

async function renderPage() {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const { ProjectsAndClientsPage } = await import('../../../pages/projects-and-clients/ProjectsAndClientsPage')
  return render(
    <QueryClientProvider client={qc}>
      <MemoryRouter>
        <ProjectsAndClientsPage />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}

beforeEach(() => {
  mockUseClients.mockReturnValue({ data: { kind: 'ok', value: [makeClient('client-1', 'Acme')] } })
  mockUseUserPreferences.mockReturnValue({
    data: { kind: 'ok', value: { lastSelectedClientId: 'client-1' } },
  })
  mockUseClientProjects.mockReturnValue({ data: { kind: 'ok', value: [] } })
  mockUseClientTimeSummary.mockReturnValue({ data: undefined })
})

describe('ProjectsAndClientsPage — Time Logged tab (US4 slice)', () => {
  it('shows empty state when time summary has no project rows', async () => {
    mockUseClientTimeSummary.mockReturnValue({
      data: { kind: 'ok', value: makeTimeSummary([]) },
    })
    await renderPage()
    expect(screen.getByText('No time logged for this client yet.')).toBeTruthy()
  })

  it('shows empty state when time summary data is not yet loaded', async () => {
    mockUseClientTimeSummary.mockReturnValue({ data: undefined })
    await renderPage()
    expect(screen.getByText('No time logged for this client yet.')).toBeTruthy()
  })

  it('renders per-project rows with correct name and hours from fixture', async () => {
    const summary = makeTimeSummary([
      { projectId: 'proj-a', projectName: 'Alpha', hours: 3.0, amount: 150 },
      { projectId: 'proj-b', projectName: 'Beta', hours: 1.5, amount: 75 },
    ])
    mockUseClientTimeSummary.mockReturnValue({
      data: { kind: 'ok', value: summary },
    })
    await renderPage()

    expect(screen.getByTestId('name-proj-a').textContent).toBe('Alpha')
    expect(screen.getByTestId('hours-proj-a').textContent).toBe('3')
    expect(screen.getByTestId('name-proj-b').textContent).toBe('Beta')
    expect(screen.getByTestId('hours-proj-b').textContent).toBe('1.5')
  })

  it('passes timeSummary only for the selected client', async () => {
    const summary = makeTimeSummary([
      { projectId: 'proj-x', projectName: 'OnlyForSelected', hours: 2, amount: 100 },
    ])
    mockUseClientTimeSummary.mockReturnValue({
      data: { kind: 'ok', value: summary },
    })
    await renderPage()

    expect(screen.getByTestId('time-logged-list')).toBeTruthy()
    expect(screen.getByText('OnlyForSelected')).toBeTruthy()
  })
})
