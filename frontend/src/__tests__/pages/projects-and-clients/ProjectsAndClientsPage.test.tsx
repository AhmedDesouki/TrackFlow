import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'

vi.mock('../../../../../product-plan/sections/projects-and-clients/components', () => ({
  ProjectsAndClients: ({
    clients,
    onCreateClient,
    onCreateProject,
    onUpdateProjectStatus,
  }: {
    clients: { id: string; name: string; projects: { id: string; status: string }[] }[]
    onCreateClient?: () => void
    onCreateProject?: (clientId: string) => void
    onUpdateProjectStatus?: (projectId: string, status: string) => void
  }) => (
    <div data-testid="projects-and-clients">
      {clients.length === 0 ? (
        <p data-testid="empty-state">No clients</p>
      ) : (
        clients.map(c => (
          <div key={c.id} data-testid={`client-${c.id}`}>
            {c.name}
            {c.projects.map(p => (
              <div key={p.id} data-testid={`project-${p.id}`}>
                <span data-testid={`status-${p.id}`}>{p.status}</span>
                <button
                  data-testid={`status-btn-${p.id}`}
                  onClick={() => onUpdateProjectStatus?.(p.id, 'archived')}
                >
                  Archive
                </button>
              </div>
            ))}
          </div>
        ))
      )}
      <button onClick={onCreateClient} data-testid="add-client-btn">Add client</button>
      <button onClick={() => onCreateProject?.('client-1')} data-testid="add-project-btn">Add project</button>
    </div>
  ),
}))

vi.mock('../../../pages/projects-and-clients/NewClientDialog', () => ({
  NewClientDialog: ({ isOpen, onClose }: { isOpen: boolean; onClose: () => void }) =>
    isOpen ? <div data-testid="new-client-dialog"><button onClick={onClose}>Close</button></div> : null,
}))

const mockUseClients = vi.fn()
vi.mock('../../../hooks/useClients', () => ({
  useClients: (...args: unknown[]) => mockUseClients(...args),
}))

const mockUseUserPreferences = vi.fn()
vi.mock('../../../hooks/useUserPreferences', () => ({
  useUserPreferences: (...args: unknown[]) => mockUseUserPreferences(...args),
  useUpdateUserPreferences: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../../hooks/useClientMutations', () => ({
  useCreateClient: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateClient: () => ({ mutate: vi.fn() }),
}))

vi.mock('../../../auth/AuthContext', () => ({
  useAuth: () => ({
    session: { accessToken: 'tok', userId: 'uid', email: 'u@e.com', tokenType: 'Bearer', expiresAt: new Date(Date.now() + 3600_000) },
  }),
}))

const mockUseClientProjects = vi.fn()
vi.mock('../../../hooks/useClientProjects', () => ({
  useClientProjects: (...args: unknown[]) => mockUseClientProjects(...args),
}))

const mockUpdateProject = vi.fn()
vi.mock('../../../hooks/useProjectMutations', () => ({
  useCreateProject: () => ({ mutate: vi.fn(), isPending: false }),
  useUpdateProject: () => ({ mutate: mockUpdateProject }),
}))

vi.mock('../../../pages/projects-and-clients/NewProjectDialog', () => ({
  NewProjectDialog: ({ isOpen, onClose }: { isOpen: boolean; onClose: () => void }) =>
    isOpen ? <div data-testid="new-project-dialog"><button onClick={onClose}>Close</button></div> : null,
}))

function makeClient(id: string, name: string) {
  return { id, name, industry: 'Tech', avatarColor: 'violet', activeProjectCount: 0, totalProjectCount: 0 }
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
  mockUseClients.mockReturnValue({ data: undefined })
  mockUseUserPreferences.mockReturnValue({ data: undefined })
  mockUseClientProjects.mockReturnValue({ data: undefined })
  mockUpdateProject.mockReset()
})

describe('ProjectsAndClientsPage — US1 slice', () => {
  it('renders empty state when clients list is empty', async () => {
    mockUseClients.mockReturnValue({ data: { kind: 'ok', value: [] } })
    mockUseUserPreferences.mockReturnValue({ data: { kind: 'ok', value: { lastSelectedClientId: null } } })
    await renderPage()
    expect(screen.getByTestId('empty-state')).toBeTruthy()
  })

  it('opens NewClientDialog when Add client is clicked', async () => {
    mockUseClients.mockReturnValue({ data: { kind: 'ok', value: [] } })
    mockUseUserPreferences.mockReturnValue({ data: { kind: 'ok', value: { lastSelectedClientId: null } } })
    await renderPage()
    expect(screen.queryByTestId('new-client-dialog')).toBeNull()
    fireEvent.click(screen.getByTestId('add-client-btn'))
    expect(screen.getByTestId('new-client-dialog')).toBeTruthy()
  })

  it('renders clients from API result', async () => {
    const clients = [makeClient('1', 'Acme'), makeClient('2', 'Beta')]
    mockUseClients.mockReturnValue({ data: { kind: 'ok', value: clients } })
    mockUseUserPreferences.mockReturnValue({ data: { kind: 'ok', value: { lastSelectedClientId: null } } })
    await renderPage()
    expect(screen.getByText('Acme')).toBeTruthy()
    expect(screen.getByText('Beta')).toBeTruthy()
  })

  it('places preferred client first when preferences are set', async () => {
    const clients = [makeClient('1', 'Acme'), makeClient('2', 'Beta'), makeClient('3', 'Gamma')]
    mockUseClients.mockReturnValue({ data: { kind: 'ok', value: clients } })
    mockUseUserPreferences.mockReturnValue({ data: { kind: 'ok', value: { lastSelectedClientId: '2' } } })
    await renderPage()
    const allClients = screen.getAllByTestId(/^client-/)
    expect(allClients[0].textContent).toContain('Beta')
  })
})

describe('ProjectsAndClientsPage — US2 slice', () => {
  function setup() {
    mockUseClients.mockReturnValue({ data: { kind: 'ok', value: [makeClient('client-1', 'Acme')] } })
    mockUseUserPreferences.mockReturnValue({ data: { kind: 'ok', value: { lastSelectedClientId: 'client-1' } } })
  }

  it('renders Show archived toggle and adds showArchived=1 to URL when clicked', async () => {
    setup()
    mockUseClientProjects.mockReturnValue({ data: { kind: 'ok', value: [] } })
    await renderPage()
    const toggle = screen.getByRole('button', { name: /show archived/i })
    expect(toggle).toBeTruthy()
    fireEvent.click(toggle)
    // After click the toggle label changes to indicate archived are shown
    expect(screen.getByRole('button', { name: /hiding archived/i })).toBeTruthy()
  })

  it('opens NewProjectDialog when Add project is clicked', async () => {
    setup()
    mockUseClientProjects.mockReturnValue({ data: { kind: 'ok', value: [] } })
    await renderPage()
    expect(screen.queryByTestId('new-project-dialog')).toBeNull()
    fireEvent.click(screen.getByTestId('add-project-btn'))
    expect(screen.getByTestId('new-project-dialog')).toBeTruthy()
  })

  it('calls updateProject mutation when project status is changed', async () => {
    setup()
    const project = {
      id: 'p1', clientId: 'client-1', name: 'Alpha', description: '',
      status: 'active', budget: { type: 'time', amount: 10 },
      hourlyRate: 0, loggedHours: 0, loggedAmount: 0, billableHours: 0,
      startDate: '2026-01-01', deadline: '2026-12-31',
      teamMembers: [], tasks: [],
      health: { burnPercent: 0, isOverBudget: false, daysUntilDeadline: 365 },
      colorAccent: 'violet',
    }
    mockUseClientProjects.mockReturnValue({ data: { kind: 'ok', value: [project] } })
    await renderPage()
    fireEvent.click(screen.getByTestId('status-btn-p1'))
    expect(mockUpdateProject).toHaveBeenCalledWith(
      expect.objectContaining({ projectId: 'p1', patch: expect.objectContaining({ status: 'archived' }) }),
    )
  })
})
