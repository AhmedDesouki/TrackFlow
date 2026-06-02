import { AlertTriangle, RefreshCw } from 'lucide-react'

interface Props { onRetry: () => void }

export function DashboardErrorState({ onRetry }: Props) {
  return (
    <div role="alert" aria-live="assertive"
         className="min-h-full bg-slate-50 dark:bg-slate-950 flex items-center justify-center p-4">
      <div className="max-w-md text-center">
        <AlertTriangle className="w-12 h-12 mx-auto text-amber-500" aria-hidden="true" />
        <h2 className="mt-4 text-xl font-semibold text-slate-900 dark:text-slate-100">
          Couldn't load the dashboard
        </h2>
        <p className="mt-2 text-sm text-slate-600 dark:text-slate-400">
          Something went wrong fetching your latest data. Try again in a moment.
        </p>
        <button type="button" onClick={onRetry}
                className="mt-6 inline-flex items-center gap-2 rounded-md bg-violet-600 px-4 py-2
                           text-sm font-medium text-white hover:bg-violet-500
                           focus:outline-none focus-visible:ring-2 focus-visible:ring-violet-500"
                autoFocus>
          <RefreshCw className="w-4 h-4" aria-hidden="true" />
          Retry
        </button>
      </div>
    </div>
  )
}
