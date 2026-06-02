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

const taskFixture = {
  id: 't1', projectId: 'p1', name: 'MyTask',
  type: 'category', status: 'open', billable: true,
  assignee: null, loggedHours: 0, dueDate: null,
}

describe('createTask', () => {
  it('calls POST /api/v1/projects/{id}/tasks with body', async () => {
    mockOk(taskFixture)
    const { createTask } = await import('../../../api/projectsAndClients/tasks')
    const req = { name: 'MyTask', type: 'category' as const }
    const result = await createTask('tok', 'p1', req)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/projects/p1/tasks`,
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify(req),
        headers: expect.objectContaining({
          'Content-Type': 'application/json',
          Authorization: 'Bearer tok',
        }),
      }),
    )
    expect(result).toEqual({ kind: 'ok', value: taskFixture })
  })

  it('returns validation result on 400', async () => {
    mockFetch.mockResolvedValueOnce({
      ok: false,
      status: 400,
      json: async () => ({ errors: { name: ['Name is required.'] } }),
    })
    const { createTask } = await import('../../../api/projectsAndClients/tasks')
    const result = await createTask('tok', 'p1', { name: '', type: 'category' })
    expect(result.kind).toBe('validation')
    if (result.kind === 'validation') {
      expect(result.errors['name']).toBeDefined()
    }
  })
})

describe('updateTask', () => {
  it('calls PATCH /api/v1/tasks/{id} with patch body', async () => {
    mockOk({ ...taskFixture, status: 'done' })
    const { updateTask } = await import('../../../api/projectsAndClients/tasks')
    const patch = { status: 'done' as const }
    await updateTask('tok', 't1', patch)
    expect(mockFetch).toHaveBeenCalledWith(
      `${BASE_URL}/api/v1/tasks/t1`,
      expect.objectContaining({
        method: 'PATCH',
        body: JSON.stringify(patch),
      }),
    )
  })

  it('returns validation result on 400 (assignee not in team)', async () => {
    mockFetch.mockResolvedValueOnce({
      ok: false,
      status: 400,
      json: async () => ({ errors: { assignee: ["Assignee 'Sarah' must be in the project's team members."] } }),
    })
    const { updateTask } = await import('../../../api/projectsAndClients/tasks')
    const result = await updateTask('tok', 't1', { assignee: 'Sarah' })
    expect(result.kind).toBe('validation')
    if (result.kind === 'validation') {
      expect(result.errors['assignee']).toBeDefined()
    }
  })
})
