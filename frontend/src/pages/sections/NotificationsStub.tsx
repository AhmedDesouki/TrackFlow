import { Bell } from 'lucide-react'

export function NotificationsStub() {
  return (
    <section className="p-8" aria-labelledby="notifications-title">
      <div className="flex items-center gap-3 mb-4">
        <Bell className="w-7 h-7 text-violet-600" strokeWidth={2} />
        <h1 id="notifications-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Notifications</h1>
      </div>
      <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
        A real notifications feed ships in a later spec. The badge will display real unread counts then; for now it stays empty.
      </p>
    </section>
  )
}
