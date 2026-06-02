import { useEffect, useRef, useState } from 'react'
import { X } from 'lucide-react'
import { useCreateClient } from '../../hooks/useClientMutations'
import type { CreateClientRequest } from '../../api/projectsAndClients/clients'

interface Props {
  isOpen: boolean
  onClose: () => void
}

interface FormErrors {
  name?: string
  industry?: string
  email?: string
  phone?: string
  website?: string
  notes?: string
}

export function NewClientDialog({ isOpen, onClose }: Props) {
  const firstInputRef = useRef<HTMLInputElement>(null)
  const createClient = useCreateClient()

  const [name, setName] = useState('')
  const [industry, setIndustry] = useState('')
  const [email, setEmail] = useState('')
  const [phone, setPhone] = useState('')
  const [website, setWebsite] = useState('')
  const [notes, setNotes] = useState('')
  const [errors, setErrors] = useState<FormErrors>({})

  useEffect(() => {
    if (isOpen) {
      firstInputRef.current?.focus()
    } else {
      setName('')
      setIndustry('')
      setEmail('')
      setPhone('')
      setWebsite('')
      setNotes('')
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
    if (!industry.trim()) errs.industry = 'Industry is required.'
    else if (industry.trim().length > 60) errs.industry = 'Industry must be 60 characters or fewer.'
    if (!email.trim()) errs.email = 'Email is required.'
    return errs
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    const errs = validate()
    if (Object.keys(errs).length > 0) {
      setErrors(errs)
      return
    }

    const req: CreateClientRequest = {
      name: name.trim(),
      industry: industry.trim(),
      email: email.trim(),
      phone: phone.trim() || null,
      website: website.trim() || null,
      notes: notes.trim() || null,
    }

    createClient.mutate(req, {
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

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center"
      role="dialog"
      aria-modal="true"
      aria-labelledby="new-client-title"
    >
      <div className="absolute inset-0 bg-black/40" onClick={onClose} aria-hidden="true" />
      <div className="relative z-10 w-full max-w-lg mx-4 bg-white dark:bg-slate-900 rounded-2xl shadow-2xl p-6 flex flex-col gap-5">
        <div className="flex items-center justify-between">
          <h2 id="new-client-title" className="text-base font-semibold text-slate-900 dark:text-white">
            New client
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
          <div className="flex flex-col gap-1">
            <label htmlFor="nc-name" className="text-sm font-medium text-slate-700 dark:text-slate-300">
              Name <span aria-hidden="true">*</span>
            </label>
            <input
              ref={firstInputRef}
              id="nc-name"
              type="text"
              value={name}
              onChange={e => setName(e.target.value)}
              maxLength={120}
              className="rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-violet-500"
              aria-required="true"
              aria-describedby={errors.name ? 'nc-name-error' : undefined}
            />
            {errors.name && (
              <p id="nc-name-error" role="alert" className="text-xs text-rose-500">
                {errors.name}
              </p>
            )}
          </div>

          <div className="flex flex-col gap-1">
            <label htmlFor="nc-industry" className="text-sm font-medium text-slate-700 dark:text-slate-300">
              Industry <span aria-hidden="true">*</span>
            </label>
            <input
              id="nc-industry"
              type="text"
              value={industry}
              onChange={e => setIndustry(e.target.value)}
              maxLength={60}
              className="rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-violet-500"
              aria-required="true"
              aria-describedby={errors.industry ? 'nc-industry-error' : undefined}
            />
            {errors.industry && (
              <p id="nc-industry-error" role="alert" className="text-xs text-rose-500">
                {errors.industry}
              </p>
            )}
          </div>

          <div className="flex flex-col gap-1">
            <label htmlFor="nc-email" className="text-sm font-medium text-slate-700 dark:text-slate-300">
              Email <span aria-hidden="true">*</span>
            </label>
            <input
              id="nc-email"
              type="email"
              value={email}
              onChange={e => setEmail(e.target.value)}
              maxLength={254}
              className="rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-violet-500"
              aria-required="true"
              aria-describedby={errors.email ? 'nc-email-error' : undefined}
            />
            {errors.email && (
              <p id="nc-email-error" role="alert" className="text-xs text-rose-500">
                {errors.email}
              </p>
            )}
          </div>

          <div className="flex flex-col gap-1">
            <label htmlFor="nc-phone" className="text-sm font-medium text-slate-700 dark:text-slate-300">
              Phone
            </label>
            <input
              id="nc-phone"
              type="tel"
              value={phone}
              onChange={e => setPhone(e.target.value)}
              maxLength={40}
              className="rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-violet-500"
            />
          </div>

          <div className="flex flex-col gap-1">
            <label htmlFor="nc-website" className="text-sm font-medium text-slate-700 dark:text-slate-300">
              Website
            </label>
            <input
              id="nc-website"
              type="url"
              value={website}
              onChange={e => setWebsite(e.target.value)}
              maxLength={400}
              placeholder="https://"
              className="rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-violet-500"
              aria-describedby={errors.website ? 'nc-website-error' : undefined}
            />
            {errors.website && (
              <p id="nc-website-error" role="alert" className="text-xs text-rose-500">
                {errors.website}
              </p>
            )}
          </div>

          <div className="flex flex-col gap-1">
            <label htmlFor="nc-notes" className="text-sm font-medium text-slate-700 dark:text-slate-300">
              Notes
            </label>
            <textarea
              id="nc-notes"
              value={notes}
              onChange={e => setNotes(e.target.value)}
              maxLength={2000}
              rows={3}
              className="rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-violet-500 resize-none"
            />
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
              disabled={createClient.isPending}
              className="px-4 py-2 text-sm rounded-lg bg-violet-600 hover:bg-violet-700 disabled:opacity-50 text-white transition-colors"
            >
              {createClient.isPending ? 'Creating…' : 'Create client'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
