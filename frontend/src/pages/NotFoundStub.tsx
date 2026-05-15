import { Compass } from 'lucide-react'

export function NotFoundStub() {
  return (
    <section className="p-8" aria-labelledby="notfound-title">
      <div className="flex items-center gap-3 mb-4">
        <Compass className="w-7 h-7 text-violet-600" strokeWidth={2} />
        <h1 id="notfound-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Page not found</h1>
      </div>
      <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
        The page you were looking for doesn't exist. Use the navigation to get somewhere useful.
      </p>
    </section>
  )
}
