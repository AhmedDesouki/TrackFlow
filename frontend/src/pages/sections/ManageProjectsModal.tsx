import { useState } from 'react'
import { X, Plus, Trash2, Edit2 } from 'lucide-react'
import { useProjects, useProjectMutations } from '../../hooks/useTimeTracker'
import type { ProjectOption } from '../../../../product-plan/sections/time-tracker/types'

const ALLOWED_COLORS = ['violet', 'amber', 'emerald', 'sky', 'rose', 'slate'] as const
type ProjectColor = (typeof ALLOWED_COLORS)[number]

const COLOR_CLASSES: Record<ProjectColor, string> = {
  violet: 'bg-violet-500',
  amber: 'bg-amber-500',
  emerald: 'bg-emerald-500',
  sky: 'bg-sky-500',
  rose: 'bg-rose-500',
  slate: 'bg-slate-500',
}

interface Props {
  open: boolean
  onClose: () => void
}

export function ManageProjectsModal({ open, onClose }: Props) {
  const { data: projects = [] } = useProjects()
  const { createMutation, updateMutation, deleteMutation, createTaskMutation, deleteTaskMutation } = useProjectMutations()

  const [newProjectName, setNewProjectName] = useState('')
  const [newProjectColor, setNewProjectColor] = useState<ProjectColor>('violet')
  const [newProjectRate, setNewProjectRate] = useState('')
  const [expandedProject, setExpandedProject] = useState<string | null>(null)
  const [newTaskName, setNewTaskName] = useState('')
  const [newTaskBillable, setNewTaskBillable] = useState(false)

  if (!open) return null

  function handleCreateProject(e: React.FormEvent) {
    e.preventDefault()
    if (!newProjectName.trim()) return
    createMutation.mutate(
      {
        name: newProjectName.trim(),
        color: newProjectColor,
        defaultHourlyRate: newProjectRate ? parseFloat(newProjectRate) : null,
      },
      {
        onSuccess: () => {
          setNewProjectName('')
          setNewProjectRate('')
          setNewProjectColor('violet')
        },
      },
    )
  }

  function handleDeleteProject(id: string) {
    if (confirm('Delete this project? Existing time entries will be preserved.')) {
      deleteMutation.mutate(id)
    }
  }

  function handleCreateTask(project: ProjectOption, e: React.FormEvent) {
    e.preventDefault()
    if (!newTaskName.trim()) return
    createTaskMutation.mutate(
      { projectId: project.id, body: { name: newTaskName.trim(), isBillable: newTaskBillable } },
      {
        onSuccess: () => {
          setNewTaskName('')
          setNewTaskBillable(false)
        },
      },
    )
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center"
      role="dialog"
      aria-modal="true"
      aria-labelledby="manage-projects-title"
    >
      {/* Backdrop */}
      <div className="absolute inset-0 bg-black/40" onClick={onClose} aria-hidden="true" />

      {/* Dialog */}
      <div className="relative z-10 w-full max-w-lg mx-4 bg-white dark:bg-slate-900 rounded-2xl shadow-2xl max-h-[80vh] flex flex-col overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-slate-200 dark:border-slate-700">
          <h2
            id="manage-projects-title"
            className="text-lg font-bold text-slate-900 dark:text-white"
            style={{ fontFamily: "'Space Grotesk', sans-serif" }}
          >
            Manage Projects
          </h2>
          <button
            onClick={onClose}
            aria-label="Close"
            className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 dark:hover:text-white hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
          >
            <X className="w-5 h-5" strokeWidth={2} />
          </button>
        </div>

        {/* Body */}
        <div className="overflow-y-auto flex-1 p-6 space-y-6" style={{ fontFamily: 'Inter, sans-serif' }}>
          {/* Existing projects */}
          {projects.length === 0 && (
            <p className="text-sm text-slate-500 dark:text-slate-400 text-center py-4">
              No projects yet. Create your first one below.
            </p>
          )}

          {projects.map((project) => (
            <div key={project.id} className="border border-slate-200 dark:border-slate-700 rounded-xl p-4">
              <div className="flex items-center gap-3">
                <span className={`w-3 h-3 rounded-full shrink-0 ${COLOR_CLASSES[project.color as ProjectColor] ?? 'bg-slate-400'}`} aria-hidden="true" />
                <span className="flex-1 font-medium text-slate-800 dark:text-slate-100 truncate">{project.name}</span>
                {project.defaultRate != null && (
                  <span className="text-sm text-slate-500 dark:text-slate-400 font-mono" style={{ fontFamily: "'JetBrains Mono', monospace" }}>
                    ${project.defaultRate}/hr
                  </span>
                )}
                <button
                  onClick={() => setExpandedProject(expandedProject === project.id ? null : project.id)}
                  aria-label={`${expandedProject === project.id ? 'Collapse' : 'Expand'} ${project.name} tasks`}
                  className="p-1.5 text-slate-400 hover:text-slate-700 dark:hover:text-white rounded-lg hover:bg-slate-100 dark:hover:bg-slate-800"
                >
                  <Edit2 className="w-4 h-4" strokeWidth={2} />
                </button>
                <button
                  onClick={() => handleDeleteProject(project.id)}
                  aria-label={`Delete ${project.name}`}
                  className="p-1.5 text-slate-400 hover:text-rose-600 rounded-lg hover:bg-slate-100 dark:hover:bg-slate-800"
                >
                  <Trash2 className="w-4 h-4" strokeWidth={2} />
                </button>
              </div>

              {/* Tasks sub-section */}
              {expandedProject === project.id && (
                <div className="mt-3 ml-6 space-y-2">
                  {project.tasks.map((task) => (
                    <div key={task.id} className="flex items-center gap-2 text-sm text-slate-600 dark:text-slate-400">
                      <span className="flex-1 truncate">{task.name}</span>
                      {task.isBillable && (
                        <span className="text-xs text-violet-600 dark:text-violet-400 font-medium">billable</span>
                      )}
                      <button
                        onClick={() => deleteTaskMutation.mutate(task.id)}
                        aria-label={`Delete task ${task.name}`}
                        className="p-1 text-slate-300 hover:text-rose-500 rounded"
                      >
                        <X className="w-3.5 h-3.5" strokeWidth={2.5} />
                      </button>
                    </div>
                  ))}

                  {/* Add task form */}
                  <form
                    onSubmit={(e) => handleCreateTask(project, e)}
                    className="flex items-center gap-2 mt-2"
                    aria-label={`Add task to ${project.name}`}
                  >
                    <input
                      type="text"
                      value={newTaskName}
                      onChange={(e) => setNewTaskName(e.target.value)}
                      placeholder="Task name"
                      aria-label="Task name"
                      className="flex-1 text-sm px-2.5 py-1.5 rounded-lg border border-slate-200 dark:border-slate-600 bg-slate-50 dark:bg-slate-800 text-slate-900 dark:text-slate-100 placeholder-slate-400 focus:outline-none focus:ring-2 focus:ring-violet-500"
                    />
                    <label className="flex items-center gap-1.5 text-xs text-slate-500 cursor-pointer select-none">
                      <input
                        type="checkbox"
                        checked={newTaskBillable}
                        onChange={(e) => setNewTaskBillable(e.target.checked)}
                        className="rounded"
                      />
                      Billable
                    </label>
                    <button
                      type="submit"
                      disabled={!newTaskName.trim()}
                      aria-label="Add task"
                      className="p-1.5 text-white bg-violet-600 hover:bg-violet-700 disabled:opacity-40 rounded-lg transition-colors"
                    >
                      <Plus className="w-4 h-4" strokeWidth={2.5} />
                    </button>
                  </form>
                </div>
              )}
            </div>
          ))}

          {/* Add project form */}
          <form onSubmit={handleCreateProject} aria-label="Add project" className="space-y-3 pt-2">
            <p className="text-sm font-semibold text-slate-700 dark:text-slate-300" style={{ fontFamily: "'Space Grotesk', sans-serif" }}>
              Add project
            </p>
            <input
              type="text"
              value={newProjectName}
              onChange={(e) => setNewProjectName(e.target.value)}
              placeholder="Project name"
              aria-label="Project name"
              className="w-full text-sm px-3 py-2 rounded-lg border border-slate-200 dark:border-slate-600 bg-slate-50 dark:bg-slate-800 text-slate-900 dark:text-slate-100 placeholder-slate-400 focus:outline-none focus:ring-2 focus:ring-violet-500"
            />
            {/* Color picker */}
            <fieldset>
              <legend className="text-xs text-slate-500 mb-1.5">Color</legend>
              <div className="flex gap-2">
                {ALLOWED_COLORS.map((color) => (
                  <button
                    key={color}
                    type="button"
                    onClick={() => setNewProjectColor(color)}
                    aria-label={color}
                    aria-pressed={newProjectColor === color}
                    className={`w-7 h-7 rounded-full ${COLOR_CLASSES[color]} transition-transform ${newProjectColor === color ? 'ring-2 ring-offset-2 ring-violet-600 scale-110' : ''}`}
                  />
                ))}
              </div>
            </fieldset>
            <input
              type="number"
              value={newProjectRate}
              onChange={(e) => setNewProjectRate(e.target.value)}
              placeholder="Hourly rate (optional)"
              aria-label="Default hourly rate"
              min={0}
              step={0.01}
              className="w-full text-sm px-3 py-2 rounded-lg border border-slate-200 dark:border-slate-600 bg-slate-50 dark:bg-slate-800 text-slate-900 dark:text-slate-100 placeholder-slate-400 focus:outline-none focus:ring-2 focus:ring-violet-500"
              style={{ fontFamily: "'JetBrains Mono', monospace" }}
            />
            <button
              type="submit"
              disabled={!newProjectName.trim() || createMutation.isPending}
              className="flex items-center gap-1.5 px-4 py-2 text-sm font-medium text-white bg-violet-600 hover:bg-violet-700 disabled:opacity-40 rounded-lg transition-colors"
            >
              <Plus className="w-4 h-4" strokeWidth={2.5} />
              Create project
            </button>
          </form>
        </div>
      </div>
    </div>
  )
}
