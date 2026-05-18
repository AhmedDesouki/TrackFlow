import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { updateTimesheetCell, type UpdateTimesheetCellBody } from '../api/timeTracker'

export function useTimesheetMutations() {
  const { session } = useAuth()
  const qc = useQueryClient()
  const token = session!.accessToken

  const [pending, setPending] = useState<UpdateTimesheetCellBody | null>(null)
  const [confirmCount, setConfirmCount] = useState(0)
  const [isConfirmOpen, setIsConfirmOpen] = useState(false)

  const doUpdate = useMutation({
    mutationFn: (body: UpdateTimesheetCellBody) => updateTimesheetCell(token, body),
    onSuccess: (result, vars) => {
      if (result.kind === 'ok') {
        setIsConfirmOpen(false)
        setPending(null)
        void qc.invalidateQueries({ queryKey: ['timesheet'] })
        void qc.invalidateQueries({ queryKey: ['time-entries'] })
        void qc.invalidateQueries({ queryKey: ['insights'] })
        void qc.invalidateQueries({ queryKey: ['gaps'] })
        void qc.invalidateQueries({ queryKey: ['clientTimeSummary'] })
      } else if (
        result.kind === 'validation' &&
        result.status === 409 &&
        result.errors['confirmationRequired']
      ) {
        const count = parseInt(result.errors['confirmationRequired'][0], 10)
        setPending(vars)
        setConfirmCount(count)
        setIsConfirmOpen(true)
      }
    },
  })

  const updateCellMutation = {
    mutate: (body: UpdateTimesheetCellBody) => doUpdate.mutate(body),
    isPending: doUpdate.isPending,
  }

  const confirmDialogState = {
    isOpen: isConfirmOpen,
    candidateCount: confirmCount,
    onConfirm: () => {
      if (pending) {
        doUpdate.mutate({ ...pending, confirmedReplacementCount: confirmCount })
      }
    },
    onCancel: () => {
      setIsConfirmOpen(false)
      setPending(null)
    },
  }

  return { updateCellMutation, confirmDialogState }
}
