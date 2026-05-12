import { Search, Plus, Briefcase } from 'lucide-react'
import type { Client, ProjectsAndClientsProps } from '../types'

const AVATAR_COLORS: Record<string, string> = {
  blue: 'bg-blue-500', violet: 'bg-violet-500', green: 'bg-green-600',
  amber: 'bg-amber-500', emerald: 'bg-emerald-500', red: 'bg-red-500',
  orange: 'bg-orange-500', pink: 'bg-pink-500', slate: 'bg-slate-500',
}

interface ClientListPanelProps {
  clients: Client[]
  totalCount: number
  selectedClientId: string | null
  searchQuery: string
  onSearch: (q: string) => void
  onSelectClient: (id: string) => void
  onCreateClient?: ProjectsAndClientsProps['onCreateClient']
}

export function ClientListPanel({
  clients,
  totalCount,
  selectedClientId,
  searchQuery,
  onSearch,
  onSelectClient,
  onCreateClient,
}: ClientListPanelProps) {
  return (
    <div className="w-72 xl:w-80 shrink-0 border-r border-slate-200 dark:border-slate-800 flex flex-col bg-white dark:bg-slate-900 overflow-hidden">
      {/* Header */}
      <div className="px-4 pt-5 pb-3 border-b border-slate-100 dark:border-slate-800/60">
        <div className="flex items-center justify-between mb-3">
          <h1
            className="text-lg font-bold text-slate-900 dark:text-white"
            style={{ fontFamily: "'Space Grotesk', sans-serif" }}
          >
            Clients
          </h1>
          <button
            onClick={() =>
              onCreateClient?.({
                name: '', email: '', phone: null, website: null,
                industry: '', notes: '', avatarColor: 'violet',
              })
            }
            className="flex items-center gap-1 px-2.5 py-1.5 text-xs font-semibold text-violet-700 dark:text-violet-300 bg-violet-50 dark:bg-violet-950/40 hover:bg-violet-100 dark:hover:bg-violet-950/70 rounded-lg transition-colors"
          >
            <Plus className="w-3.5 h-3.5" strokeWidth={2.5} />
            Add client
          </button>
        </div>

        {/* Search */}
        <div className="relative">
          <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" strokeWidth={2} />
          <input
            type="text"
            value={searchQuery}
            onChange={e => onSearch(e.target.value)}
            placeholder="Search clients…"
            className="w-full pl-8 pr-3 py-1.5 text-sm bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-lg text-slate-900 dark:text-white placeholder-slate-400 dark:placeholder-slate-500 focus:outline-none focus:ring-2 focus:ring-violet-500/40 focus:border-violet-500 dark:focus:border-violet-400 transition"
          />
        </div>
      </div>

      {/* Count */}
      <div className="px-4 py-1.5 text-[11px] font-medium text-slate-400 dark:text-slate-500 border-b border-slate-100 dark:border-slate-800/40">
        {clients.length === totalCount
          ? `${totalCount} client${totalCount !== 1 ? 's' : ''}`
          : `${clients.length} of ${totalCount}`}
      </div>

      {/* List */}
      <div className="flex-1 overflow-y-auto">
        {clients.length === 0 ? (
          <div className="flex items-center justify-center py-12 px-4 text-center">
            <p className="text-sm text-slate-400 dark:text-slate-500">No clients match your search.</p>
          </div>
        ) : (
          <ul>
            {clients.map(client => {
              const isSelected = client.id === selectedClientId
              const activeCount = client.projects.filter(p => p.status === 'active').length
              const avatarBg = AVATAR_COLORS[client.avatarColor] ?? 'bg-slate-500'

              return (
                <li key={client.id}>
                  <button
                    onClick={() => onSelectClient(client.id)}
                    className={[
                      'w-full text-left px-3 py-3 flex items-center gap-3 border-l-2 transition-all',
                      isSelected
                        ? 'border-l-violet-600 dark:border-l-violet-400 bg-violet-50 dark:bg-violet-950/25'
                        : 'border-l-transparent hover:bg-slate-50 dark:hover:bg-slate-800/50',
                    ].join(' ')}
                  >
                    {/* Avatar */}
                    <div className={`w-8 h-8 rounded-lg flex items-center justify-center shrink-0 ${avatarBg}`}>
                      <span className="text-xs font-bold text-white leading-none">{client.name.charAt(0)}</span>
                    </div>

                    {/* Info */}
                    <div className="flex-1 min-w-0">
                      <p className={`text-sm font-semibold truncate ${
                        isSelected ? 'text-violet-900 dark:text-violet-100' : 'text-slate-900 dark:text-white'
                      }`}>
                        {client.name}
                      </p>
                      <div className="flex items-center gap-1.5 mt-0.5">
                        <span className="text-xs text-slate-400 dark:text-slate-500 truncate">{client.industry}</span>
                        {activeCount > 0 && (
                          <>
                            <span className="text-slate-300 dark:text-slate-700 select-none">·</span>
                            <span className="text-xs text-slate-400 dark:text-slate-500 flex items-center gap-0.5 shrink-0">
                              <Briefcase className="w-3 h-3" strokeWidth={1.75} />
                              {activeCount}
                            </span>
                          </>
                        )}
                        {client.projects.length === 0 && (
                          <span className="text-xs text-slate-300 dark:text-slate-600">No projects</span>
                        )}
                      </div>
                    </div>
                  </button>
                </li>
              )
            })}
          </ul>
        )}
      </div>
    </div>
  )
}
