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

describe('listClients', () => {
  it('calls GET /api/v1/clients with auth header', async () => {
    mockOk([])
    const { listClients } = await import('../../../api/projectsAndClients/clients')
    const result = await listClients('tok')
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/clients`,
      expect.objectContaining({
        headers: expect.objectContaining({ Authorization: 'Bearer tok' }),
      }),
    )
    expect(result).toEqual({ kind: 'ok', value: [] })
  })

  it('appends search param when provided', async () => {
    mockOk([])
    const { listClients } = await import('../../../api/projectsAndClients/clients')
    await listClients('tok', 'acme')
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/clients?search=acme`,
      expect.any(Object),
    )
  })
})

describe('createClient', () => {
  it('calls POST /api/v1/clients with body', async () => {
    const fixture = {
      id: '1', name: 'Acme', industry: 'Tech', email: 'a@b.com',
      phone: null, website: null, notes: '', avatarColor: 'violet',
      createdAt: '2026-01-01T00:00:00Z',
      stats: { projectCountByStatus: { active: 0, onHold: 0, completed: 0, archived: 0 }, totalHours: 0, totalAmount: 0 },
    }
    mockOk(fixture)
    const { createClient } = await import('../../../api/projectsAndClients/clients')
    const req = { name: 'Acme', industry: 'Tech', email: 'a@b.com' }
    const result = await createClient('tok', req)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/clients`,
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify(req),
        headers: expect.objectContaining({ 'Content-Type': 'application/json' }),
      }),
    )
    expect(result).toEqual({ kind: 'ok', value: fixture })
  })
})

describe('updateClient', () => {
  it('calls PATCH /api/v1/clients/{id} with body', async () => {
    const fixture = {
      id: 'abc', name: 'New Name', industry: 'Tech', email: 'a@b.com',
      phone: null, website: null, notes: '', avatarColor: 'violet',
      createdAt: '2026-01-01T00:00:00Z',
      stats: { projectCountByStatus: { active: 0, onHold: 0, completed: 0, archived: 0 }, totalHours: 0, totalAmount: 0 },
    }
    mockOk(fixture)
    const { updateClient } = await import('../../../api/projectsAndClients/clients')
    const req = { name: 'New Name' }
    await updateClient('tok', 'abc', req)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/clients/abc`,
      expect.objectContaining({
        method: 'PATCH',
        body: JSON.stringify(req),
      }),
    )
  })
})
