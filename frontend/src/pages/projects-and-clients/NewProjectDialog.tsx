import { useEffect, useRef, useState } from 'react'
import { X } from 'lucide-react'
import { useCreateProject } from '../../hooks/useProjectMutations'
import type { CreateProjectRequest, BudgetType } from '../../api/projectsAndClients/projects'

interface Props {
  isOpen: boolean
  clientId: string
  onClose: () => void
}

interface FormErrors {
  name?: string
  description?: string
  budget?: string
  'budget.Amount'?: string
  hourlyRate?: string
  startDate?: string
  deadline?: string
  teamMembers?: string
  project?: string
}

export function NewProjectDialog({ isOpen, clientId, onClose }: Props) {
  const firstInputRef = useRef<HTMLInputElement>(null)
  const createProject = useCreateProject(clientId)

  const today = new Date().toISOString().slice(0, 10)

  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [budgetType, setBudgetType] = useState<BudgetType>('time')
  const [budgetAmount, setBudgetAmount] = useState('')
  const [hourlyRate, setHourlyRate] = useState('0')
  const [startDate, setStartDate] = useState(today)
  const [deadline, setDeadline] = useState('')
  const [errors, setErrors] = useState<FormErrors>({})

  useEffect(() => {
    if (isOpen) {
      firstInputRef.current?.focus()
    } else {
      setName('')
      setDescription('')
      setBudgetType('time')
      setBudgetAmount('')
      setHourlyRate('0')
      setStartDate(today)
      setDeadline('')
      setErrors({})
    }
  }, [isOpen, today])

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
    if (description.length > 2000) errs.description = 'Description must be 2000 characters or fewer.'
    const amount = parseFloat(budgetAmount)
    if (!budgetAmount || isNaN(amount) || amount <= 0)
      errs['budget.Amount'] = 'Budget.Amount must be greater than zero.'
    const rate = parseFloat(hourlyRate)
    if (isNaN(rate) || rate < 0) errs.hourlyRate = 'Hourly rate must be 0 or more.'
    if (!startDate) errs.startDate = 'Start date is required.'
    if (!deadline) errs.deadline = 'Deadline is required.'
    else if (startDate && deadline < startDate)
      errs.deadline = 'Deadline must be on or after StartDate.'
    return errs
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    const errs = validate()
    if (Object.keys(errs).length > 0) {
      setErrors(errs)
      return
    }

    const req: CreateProjectRequest = {
      name: name.trim(),
      description: description.trim() || undefined,
      budget: { type: budgetType, amount: parseFloat(budgetAmount) },
      hourlyRate: parseFloat(hourlyRate) || 0,
      startDate,
      deadline,
    }

    createProject.mutate(req, {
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
      aria-labelledby="new-project-title"
    >
      <div className="absolute inset-0 bg-black/40" onClick={onClose} aria-hidden="true" />
      <div className="relative z-10 w-full max-w-lg mx-4 bg-white dark:bg-slate-900 rounded-2xl shadow-2xl p-6 flex flex-col gap-5 max-h-[90vh] overflow-y-auto">
        <div className="flex items-center justify-between">
          <h2 id="new-project-title" className="text-base font-semibold text-slate-900 dark:text-white">
            New project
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
          {errors.project && (
            <p role="alert" className={errorClass}>{errors.project}</p>
          )}

          <div className="flex flex-col gap-1">
            <label htmlFor="np-name" className={labelClass}>
              Name <span aria-hidden="true">*</span>
            </label>
            <input
              ref={firstInputRef}
              id="np-name"
              type="text"
              value={name}
              onChange={e => setName(e.target.value)}
              maxLength={120}
              className={inputClass}
              aria-required="true"
              aria-describedby={errors.name ? 'np-name-error' : undefined}
            />
            {errors.name && (
              <p id="np-name-error" role="alert" className={errorClass}>{errors.name}</p>
            )}
          </div>

          <div className="flex flex-col gap-1">
            <label htmlFor="np-description" className={labelClass}>Description</label>
            <textarea
              id="np-description"
              value={description}
              onChange={e => setDescription(e.target.value)}
              maxLength={2000}
              rows={2}
              className={`${inputClass} resize-none`}
              aria-describedby={errors.description ? 'np-desc-error' : undefined}
            />
            {errors.description && (
              <p id="np-desc-error" role="alert" className={errorClass}>{errors.description}</p>
            )}
          </div>

          <div className="flex gap-3">
            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="np-budget-type" className={labelClass}>
                Budget type <span aria-hidden="true">*</span>
              </label>
              <select
                id="np-budget-type"
                value={budgetType}
                onChange={e => setBudgetType(e.target.value as BudgetType)}
                className={inputClass}
              >
                <option value="time">Hours</option>
                <option value="money">Money</option>
              </select>
            </div>
            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="np-budget-amount" className={labelClass}>
                Budget amount <span aria-hidden="true">*</span>
              </label>
              <input
                id="np-budget-amount"
                type="number"
                min="0.01"
                step="any"
                value={budgetAmount}
                onChange={e => setBudgetAmount(e.target.value)}
                className={inputClass}
                aria-required="true"
                aria-describedby={errors['budget.Amount'] ? 'np-budget-error' : undefined}
              />
              {errors['budget.Amount'] && (
                <p id="np-budget-error" role="alert" className={errorClass}>
                  {errors['budget.Amount']}
                </p>
              )}
            </div>
          </div>

          <div className="flex flex-col gap-1">
            <label htmlFor="np-rate" className={labelClass}>Hourly rate ($)</label>
            <input
              id="np-rate"
              type="number"
              min="0"
              step="any"
              value={hourlyRate}
              onChange={e => setHourlyRate(e.target.value)}
              className={inputClass}
              aria-describedby={errors.hourlyRate ? 'np-rate-error' : undefined}
            />
            {errors.hourlyRate && (
              <p id="np-rate-error" role="alert" className={errorClass}>{errors.hourlyRate}</p>
            )}
          </div>

          <div className="flex gap-3">
            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="np-start" className={labelClass}>
                Start date <span aria-hidden="true">*</span>
              </label>
              <input
                id="np-start"
                type="date"
                value={startDate}
                onChange={e => setStartDate(e.target.value)}
                className={inputClass}
                aria-required="true"
                aria-describedby={errors.startDate ? 'np-start-error' : undefined}
              />
              {errors.startDate && (
                <p id="np-start-error" role="alert" className={errorClass}>{errors.startDate}</p>
              )}
            </div>
            <div className="flex flex-col gap-1 flex-1">
              <label htmlFor="np-deadline" className={labelClass}>
                Deadline <span aria-hidden="true">*</span>
              </label>
              <input
                id="np-deadline"
                type="date"
                value={deadline}
                onChange={e => setDeadline(e.target.value)}
                className={inputClass}
                aria-required="true"
                aria-describedby={errors.deadline ? 'np-deadline-error' : undefined}
              />
              {errors.deadline && (
                <p id="np-deadline-error" role="alert" className={errorClass}>{errors.deadline}</p>
              )}
            </div>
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
              disabled={createProject.isPending}
              className="px-4 py-2 text-sm rounded-lg bg-violet-600 hover:bg-violet-700 disabled:opacity-50 text-white transition-colors"
            >
              {createProject.isPending ? 'Creating…' : 'Create project'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
