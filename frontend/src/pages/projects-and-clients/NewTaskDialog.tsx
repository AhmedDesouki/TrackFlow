import { useEffect, useRef, useState } from 'react'
import { X } from 'lucide-react'
import { useCreateTask } from '../../hooks/useTaskMutations'
import type { CreateTaskRequest } from '../../api/projectsAndClients/tasks'
import type { Project } from '../../api/projectsAndClients/projects'

interface Props {
  isOpen: boolean
  project: Project
  onClose: () => void
}

interface FormErrors {
  name?: string
  type?: string
  status?: string
  assignee?: string
  estimatedHours?: string
  dueDate?: string
  task?: string
}

export function NewTaskDialog({ isOpen, project, onClose }: Props) {
  const firstInputRef = useRef<HTMLInputElement>(null)
  const createTask = useCreateTask(project.clientId, project.id)

  const [name, setName] = useState('')
  const [type, setType] = useState<'category' | 'deliverable'>('category')
  const [status, setStatus] = useState<'open' | 'in-progress' | 'done'>('open')
  const [billable, setBillable] = useState(true)
  const [assignee, setAssignee] = useState('')
  const [estimatedHours, setEstimatedHours] = useState('')
  const [dueDate, setDueDate] = useState('')
  const [errors, setErrors] = useState<FormErrors>({})

  useEffect(() => {
    if (isOpen) {
      firstInputRef.current?.focus()
    } else {
      setName('')
      setType('category')
      setStatus('open')
      setBillable(true)
      setAssignee('')
      setEstimatedHours('')
      setDueDate('')
      setErrors({})
    }
  }, [isOpen])

  useEffect(() => {
    if (!isOpen) return
    const handler = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose() }
    window.addEventListener('keydown', handler)
    return () => window.removeEventListener('keydown', handler)
  }, [isOpen, onClose])

  if (!isOpen) return null

  function validate(): FormErrors {
    const errs: FormErrors = {}
    if (!name.trim()) errs.name = 'Name is required.'
    else if (name.trim().length > 120) errs.name = 'Name must be 120 characters or fewer.'
    if (estimatedHours !== '') {
      const h = parseFloat(estimatedHours)
      if (isNaN(h) || h < 0) errs.estimatedHours = 'Estimated hours must be 0 or more.'
    }
    if (dueDate && project.startDate && dueDate < project.startDate)
      errs.dueDate = `Due date must be on or after the project start date (${project.startDate}).`
    return errs
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    const errs = validate()
    if (Object.keys(errs).length > 0) {
      setErrors(errs)
      return
    }

    const req: CreateTaskRequest = {
      name: name.trim(),
      type,
      status,
      billable,
      assignee: assignee || null,
      estimatedHours: estimatedHours !== '' ? parseFloat(estimatedHours) : null,
      dueDate: dueDate || null,
    }

    createTask.mutate(req, {
      onSuccess: (result) => {
        if (result.kind === 'ok') {
          onClose()
        } else if (result.kind === 'validation') {
          const apiErrors: FormErrors = {}
          for (const [field, msgs] of Object.entries(result.errors)) {
            (apiErrors as Record<string, string>)[field] = msgs[0] ?? ''
          }
          setErrors(apiErrors)
        }
      },
    })
  }

  const inputClass =
    'rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-violet-500'
  const labelClass = 'text-sm font-medium text-slate-700 dark:text-slate-300'
  const errorClass = 'text-xs text-rose-500'

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center"
      role="dialog"
      aria-modal="true"
      aria-labelledby="new-task-title"
    >
      <div className="absolute inset-0 bg-black/40" onClick={onClose} aria-hidden="true" />
      <div className="relative z-10 w-full max-w-lg mx-4 bg-white dark:bg-slate-900 rounded-2xl shadow-2xl p-6 flex flex-col gap-5 max-h-[90vh] overflow-y-auto">
        <div className="flex items-center justify-between">
          <h2 id="new-task-title" className="text-base font-semibold text-slate-900 dark:text-white">
            New task
          </h2>
          <button
            type="button"
            onClick={onClose}
            className="p-1 rounded-lg text-slate-400 hover:text-slate-700 dark:hover:text-slate-200 transition-colors"
            aria-label="Close"
          >
            <X size={18} />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="flex flex-col gap-4" noValidate>
          {errors.task && (
            <p role="alert" className={errorClass}>{errors.task}</p>
          )}

          <div className="flex flex-col gap-1">
            <label htmlFor="nt-name" className={labelClass}>
              Name <span aria-hidden="true">*</span>
            </label>
            <input
              ref={firstInputRef}
              id="nt-name"
              type="text"
              value={name}
              onChange={e => setName(e.target.value)}
              maxLength={120}
              className={inputClass}
              aria-required="true"
              aria-describedby={errors.name ? 'nt-name-error' : undefined}
            />
            {errors.name && (
              <p id="nt-name-error" role="alert" className={errorClass}>{errors.name}</p>
            )}
          </div>

          <div className="flex gap-3">
            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="nt-type" className={labelClass}>
                Type <span aria-hidden="true">*</span>
              </label>
              <select
                id="nt-type"
                value={type}
                onChange={e => setType(e.target.value as 'category' | 'deliverable')}
                className={inputClass}
                aria-required="true"
              >
                <option value="category">Category</option>
                <option value="deliverable">Deliverable</option>
              </select>
            </div>

            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="nt-status" className={labelClass}>Status</label>
              <select
                id="nt-status"
                value={status}
                onChange={e => setStatus(e.target.value as 'open' | 'in-progress' | 'done')}
                className={inputClass}
              >
                <option value="open">Open</option>
                <option value="in-progress">In progress</option>
                <option value="done">Done</option>
              </select>
            </div>
          </div>

          {project.teamMembers.length > 0 && (
            <div className="flex flex-col gap-1">
              <label htmlFor="nt-assignee" className={labelClass}>Assignee</label>
              <select
                id="nt-assignee"
                value={assignee}
                onChange={e => setAssignee(e.target.value)}
                className={inputClass}
                aria-describedby={errors.assignee ? 'nt-assignee-error' : undefined}
              >
                <option value="">(unassigned)</option>
                {project.teamMembers.map(m => (
                  <option key={m} value={m}>{m}</option>
                ))}
              </select>
              {errors.assignee && (
                <p id="nt-assignee-error" role="alert" className={errorClass}>{errors.assignee}</p>
              )}
            </div>
          )}

          <div className="flex gap-3">
            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="nt-hours" className={labelClass}>Estimated hours</label>
              <input
                id="nt-hours"
                type="number"
                min="0"
                step="any"
                value={estimatedHours}
                onChange={e => setEstimatedHours(e.target.value)}
                className={inputClass}
                aria-describedby={errors.estimatedHours ? 'nt-hours-error' : undefined}
              />
              {errors.estimatedHours && (
                <p id="nt-hours-error" role="alert" className={errorClass}>{errors.estimatedHours}</p>
              )}
            </div>

            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="nt-due" className={labelClass}>Due date</label>
              <input
                id="nt-due"
                type="date"
                value={dueDate}
                onChange={e => setDueDate(e.target.value)}
                className={inputClass}
                aria-describedby={errors.dueDate ? 'nt-due-error' : undefined}
              />
              {errors.dueDate && (
                <p id="nt-due-error" role="alert" className={errorClass}>{errors.dueDate}</p>
              )}
            </div>
          </div>

          <div className="flex items-center gap-2">
            <input
              id="nt-billable"
              type="checkbox"
              checked={billable}
              onChange={e => setBillable(e.target.checked)}
              className="h-4 w-4 rounded border-slate-300 text-violet-600 focus:ring-violet-500"
            />
            <label htmlFor="nt-billable" className={labelClass}>Billable</label>
          </div>

          <div className="flex gap-3 justify-end pt-1">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 text-sm rounded-lg border border-slate-200 dark:border-slate-700 text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={createTask.isPending}
              className="px-4 py-2 text-sm rounded-lg bg-violet-600 hover:bg-violet-700 disabled:opacity-50 text-white transition-colors"
            >
              {createTask.isPending ? 'Creating…' : 'Create task'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
