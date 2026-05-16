import { describe, it, expect, vi } from 'vitest'
import { render, screen, fireEvent } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

// Mock the hooks used in the modal
const mockCreateMutation = { mutate: vi.fn(), isPending: false }
const mockDeleteMutation = { mutate: vi.fn() }
const mockCreateTaskMutation = { mutate: vi.fn() }
const mockDeleteTaskMutation = { mutate: vi.fn() }

vi.mock('../../../hooks/useTimeTracker', () => ({
  useProjects: () => ({
    data: [
      {
        id: 'proj-1',
        name: 'Alpha Project',
        color: 'violet',
        defaultRate: 100,
        client: null,
        tasks: [{ id: 'task-1', name: 'Design', isBillable: true }],
      },
    ],
  }),
  useProjectMutations: () => ({
    createMutation: mockCreateMutation,
    updateMutation: { mutate: vi.fn() },
    deleteMutation: mockDeleteMutation,
    createTaskMutation: mockCreateTaskMutation,
    updateTaskMutation: { mutate: vi.fn() },
    deleteTaskMutation: mockDeleteTaskMutation,
  }),
}))

async function renderModal(open = true) {
  const qc = new QueryClient()
  const { ManageProjectsModal } = await import('../../../pages/sections/ManageProjectsModal')
  return render(
    <QueryClientProvider client={qc}>
      <ManageProjectsModal open={open} onClose={vi.fn()} />
    </QueryClientProvider>,
  )
}

describe('ManageProjectsModal', () => {
  it('(a) renders the modal title when open', async () => {
    await renderModal(true)
    expect(screen.getByText('Manage Projects')).toBeInTheDocument()
  })

  it('(b) renders existing projects', async () => {
    await renderModal(true)
    expect(screen.getByText('Alpha Project')).toBeInTheDocument()
  })

  it('(c) does not render when closed', async () => {
    await renderModal(false)
    expect(screen.queryByText('Manage Projects')).not.toBeInTheDocument()
  })

  it('(d) submits create project form', async () => {
    await renderModal(true)
    const nameInput = screen.getByLabelText('Project name')
    fireEvent.change(nameInput, { target: { value: 'New Project' } })
    const submitBtn = screen.getByText('Create project')
    fireEvent.click(submitBtn)
    expect(mockCreateMutation.mutate).toHaveBeenCalledWith(
      expect.objectContaining({ name: 'New Project' }),
      expect.any(Object),
    )
  })

  it('(e) expand project shows tasks', async () => {
    await renderModal(true)
    const editBtn = screen.getByLabelText('Expand Alpha Project tasks')
    fireEvent.click(editBtn)
    expect(screen.getByText('Design')).toBeInTheDocument()
  })

  it('(f) has accessible dialog role', async () => {
    await renderModal(true)
    const dialog = screen.getByRole('dialog')
    expect(dialog).toBeInTheDocument()
    expect(dialog).toHaveAttribute('aria-modal', 'true')
  })
})
