import { useEffect, useRef } from 'react'

interface Props {
  isOpen: boolean
  candidateCount: number
  onConfirm: () => void
  onCancel: () => void
}

export function ConfirmCellReplaceDialog({ isOpen, candidateCount, onConfirm, onCancel }: Props) {
  const confirmRef = useRef<HTMLButtonElement>(null)

  // Focus the confirm button when the dialog opens
  useEffect(() => {
    if (isOpen) confirmRef.current?.focus()
  }, [isOpen])

  // Close on Escape
  useEffect(() => {
    if (!isOpen) return
    const handler = (e: KeyboardEvent) => { if (e.key === 'Escape') onCancel() }
    window.addEventListener('keydown', handler)
    return () => window.removeEventListener('keydown', handler)
  }, [isOpen, onCancel])

  if (!isOpen) return null

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center"
      role="alertdialog"
      aria-modal="true"
      aria-labelledby="confirm-replace-title"
      aria-describedby="confirm-replace-desc"
    >
      <div className="absolute inset-0 bg-black/40" onClick={onCancel} aria-hidden="true" />
      <div className="relative z-10 w-full max-w-sm mx-4 bg-white dark:bg-slate-900 rounded-2xl shadow-2xl p-6 flex flex-col gap-4">
        <h2 id="confirm-replace-title" className="text-base font-semibold text-slate-900 dark:text-white">
          Replace {candidateCount} {candidateCount === 1 ? 'entry' : 'entries'}?
        </h2>
        <p id="confirm-replace-desc" className="text-sm text-slate-600 dark:text-slate-300">
          This will replace {candidateCount} existing {candidateCount === 1 ? 'entry' : 'entries'}. Continue?
        </p>
        <div className="flex gap-3 justify-end">
          <button
            type="button"
            onClick={onCancel}
            className="px-4 py-2 text-sm rounded-lg border border-slate-200 dark:border-slate-700 text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
          >
            Cancel
          </button>
          <button
            ref={confirmRef}
            type="button"
            onClick={onConfirm}
            className="px-4 py-2 text-sm rounded-lg bg-violet-600 hover:bg-violet-700 text-white transition-colors"
          >
            Replace
          </button>
        </div>
      </div>
    </div>
  )
}
