import { Users2 } from 'lucide-react'

export function TeamStub() {
  return (
    <section className="p-8" aria-labelledby="team-title">
      <div className="flex items-center gap-3 mb-4">
        <Users2 className="w-7 h-7 text-violet-600" strokeWidth={2} />
        <h1 id="team-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Team Management</h1>
      </div>
      <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
        Team management ships in Spec 006. This placeholder confirms the route resolves inside the authenticated shell.
      </p>
    </section>
  )
}
