import { LayoutDashboard } from 'lucide-react'

export function DashboardStub() {
  return (
    <section className="p-8" aria-labelledby="dashboard-title">
      <div className="flex items-center gap-3 mb-4">
        <LayoutDashboard className="w-7 h-7 text-violet-600" strokeWidth={2} />
        <h1 id="dashboard-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Dashboard</h1>
      </div>
      <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
        The dashboard ships in Spec 004 — Dashboard. This placeholder confirms the route resolves inside the authenticated shell.
      </p>
    </section>
  )
}
