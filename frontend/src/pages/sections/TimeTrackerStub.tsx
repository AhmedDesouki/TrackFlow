import { Timer } from 'lucide-react'

export function TimeTrackerStub() {
  return (
    <section className="p-8" aria-labelledby="time-tracker-title">
      <div className="flex items-center gap-3 mb-4">
        <Timer className="w-7 h-7 text-violet-600" strokeWidth={2} />
        <h1 id="time-tracker-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Time Tracker</h1>
      </div>
      <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
        Time-tracking ships in Spec 002 — Time Tracker. This placeholder confirms the route resolves inside the authenticated shell.
      </p>
    </section>
  )
}
