import { describe, it, expect, vi, beforeEach } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'

vi.mock('../../../../../product-plan/sections/projects-and-clients/components', () => ({
  ProjectsAndClients: ({
    clients,
    onCreateClient,
  }: {
    clients: { id: string; name: string }[]
    onCreateClient?: () => void
  }) => (
    <div data-testid="projects-and-clients">
      {clients.length === 0 ? (
        <p data-testid="empty-state">No clients</p>
      ) : (
        clients.map(c => <div key={c.id} data-testid={`client-${c.id}`}>{c.name}</div>)
      )}
      <button onClick={onCreateClient} data-testid="add-client-btn">Add client</button>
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
    expect(allClients[0].textContent).toBe('Beta')
  })
})
