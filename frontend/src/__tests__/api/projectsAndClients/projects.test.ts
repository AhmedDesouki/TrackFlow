import { describe, it, expect, vi, beforeEach } from 'vitest'

const BASE_URL = 'http://localhost:5141'

const mockFetch = vi.fn()
vi.stubGlobal('fetch', mockFetch)

function mockOk(body: unknown) {
  mockFetch.mockResolvedValueOnce({
    ok: true,
    json: async () => body,
  })
}

beforeEach(() => {
  mockFetch.mockReset()
})

const projectFixture = {
  id: 'p1', clientId: 'c1', name: 'Alpha', description: '',
  status: 'active', budget: { type: 'time', amount: 10 },
  hourlyRate: 0, loggedHours: 0, loggedAmount: 0, billableHours: 0,
  startDate: '2026-01-01', deadline: '2026-12-31',
  teamMembers: [], tasks: [],
  health: { burnPercent: 0, isOverBudget: false, daysUntilDeadline: 365 },
  colorAccent: 'violet',
}

describe('listClientProjects', () => {
  it('calls GET /api/v1/clients/{id}/projects?showArchived=false', async () => {
    mockOk([projectFixture])
    const { listClientProjects } = await import('../../../api/projectsAndClients/projects')
    const result = await listClientProjects('tok', 'c1', false)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/clients/c1/projects?showArchived=false`,
      expect.objectContaining({
        headers: expect.objectContaining({ Authorization: 'Bearer tok' }),
      }),
    )
    expect(result).toEqual({ kind: 'ok', value: [projectFixture] })
  })

  it('calls GET with showArchived=true when flag is set', async () => {
    mockOk([])
    const { listClientProjects } = await import('../../../api/projectsAndClients/projects')
    await listClientProjects('tok', 'c1', true)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/clients/c1/projects?showArchived=true`,
      expect.any(Object),
    )
  })
})

describe('createProject', () => {
  it('calls POST /api/v1/clients/{id}/projects with body', async () => {
    mockOk(projectFixture)
    const { createProject } = await import('../../../api/projectsAndClients/projects')
    const req = {
      name: 'Alpha',
      budget: { type: 'time' as const, amount: 10 },
      hourlyRate: 0,
      startDate: '2026-01-01',
      deadline: '2026-12-31',
    }
    const result = await createProject('tok', 'c1', req)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/clients/c1/projects`,
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify(req),
        headers: expect.objectContaining({ 'Content-Type': 'application/json' }),
      }),
    )
    expect(result).toEqual({ kind: 'ok', value: projectFixture })
  })
})

describe('updateProject', () => {
  it('calls PATCH /api/v1/projects/{id} with patch body', async () => {
    mockOk({ ...projectFixture, colorAccent: 'sky' })
    const { updateProject } = await import('../../../api/projectsAndClients/projects')
    const patch = { colorAccent: 'sky' }
    await updateProject('tok', 'p1', patch)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/projects/p1`,
      expect.objectContaining({
        method: 'PATCH',
        body: JSON.stringify(patch),
      }),
    )
  })

  it('returns validation result on 400', async () => {
    mockFetch.mockResolvedValueOnce({
      ok: false,
      status: 400,
      json: async () => ({ errors: { project: ['StartDate cannot be changed.'] } }),
    })
    const { updateProject } = await import('../../../api/projectsAndClients/projects')
    const result = await updateProject('tok', 'p1', { startDate: '2027-01-01' })
    expect(result.kind).toBe('validation')
  })
})
