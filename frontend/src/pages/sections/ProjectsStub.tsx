import { FolderKanban } from 'lucide-react'

export function ProjectsStub() {
  return (
    <section className="p-8" aria-labelledby="projects-title">
      <div className="flex items-center gap-3 mb-4">
        <FolderKanban className="w-7 h-7 text-violet-600" strokeWidth={2} />
        <h1 id="projects-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Projects &amp; Clients</h1>
      </div>
      <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
        Projects and client management ships in Spec 003. This placeholder confirms the route resolves inside the authenticated shell.
      </p>
    </section>
  )
}
