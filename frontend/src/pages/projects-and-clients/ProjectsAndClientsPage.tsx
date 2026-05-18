import { useDeferredValue, useMemo, useState } from 'react'
import { ProjectsAndClients } from '../../../../product-plan/sections/projects-and-clients/components'
import type { Client } from '../../../../product-plan/sections/projects-and-clients/types'
import { NewClientDialog } from './NewClientDialog'
import { useClients } from '../../hooks/useClients'
import { useUserPreferences, useUpdateUserPreferences } from '../../hooks/useUserPreferences'
import { useUpdateClient } from '../../hooks/useClientMutations'

export function ProjectsAndClientsPage() {
  const [search, setSearch] = useState('')
  const deferredSearch = useDeferredValue(search)
  const [dialogOpen, setDialogOpen] = useState(false)

  const { data: clientsResult } = useClients(deferredSearch || undefined)
  const { data: prefsResult } = useUserPreferences()
  const updatePrefs = useUpdateUserPreferences()
  const updateClient = useUpdateClient()

  const preferredClientId =
    prefsResult?.kind === 'ok' ? prefsResult.value.lastSelectedClientId : null

  const rawClients = clientsResult?.kind === 'ok' ? clientsResult.value : []

  const clients = useMemo<Client[]>(() => {
    const mapped = rawClients.map(c => ({
      id: c.id,
      name: c.name,
      industry: c.industry,
      email: '',
      phone: null,
      website: null,
      notes: '',
      avatarColor: c.avatarColor,
      createdAt: '',
      projects: [],
      timeSummary: {
        totalHours: 0,
        billableHours: 0,
        nonBillableHours: 0,
        totalAmount: 0,
        byProject: [],
      },
    }))

    if (!preferredClientId) return mapped
    const idx = mapped.findIndex(c => c.id === preferredClientId)
    if (idx <= 0) return mapped
    return [mapped[idx], ...mapped.slice(0, idx), ...mapped.slice(idx + 1)]
  }, [rawClients, preferredClientId])

  function handleCreateClient() {
    setDialogOpen(true)
  }

  function handleUpdateClient(
    clientId: string,
    updates: Partial<Pick<Client, 'name' | 'email' | 'phone' | 'website' | 'notes'>>,
  ) {
    updateClient.mutate({ id: clientId, req: updates })
  }

  return (
    <>
      <ProjectsAndClients
        clients={clients}
        onCreateClient={handleCreateClient}
        onUpdateClient={handleUpdateClient}
      />
      <NewClientDialog isOpen={dialogOpen} onClose={() => setDialogOpen(false)} />
    </>
  )
}
