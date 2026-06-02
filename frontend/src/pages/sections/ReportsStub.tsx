import { FileBarChart2 } from 'lucide-react'

export function ReportsStub() {
  return (
    <section className="p-8" aria-labelledby="reports-title">
      <div className="flex items-center gap-3 mb-4">
        <FileBarChart2 className="w-7 h-7 text-violet-600" strokeWidth={2} />
        <h1 id="reports-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Reports &amp; Invoices</h1>
      </div>
      <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
        Reporting and invoicing ships in Spec 005. This placeholder confirms the route resolves inside the authenticated shell.
      </p>
    </section>
  )
}
