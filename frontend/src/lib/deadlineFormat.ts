import { differenceInCalendarDays, parseISO } from 'date-fns';

export function formatDeadline(
  deadlineYmd: string,
  todayYmd: string
): { label: string; severity: 'normal' | 'warning' | 'danger' } {
  const diff = differenceInCalendarDays(parseISO(deadlineYmd), parseISO(todayYmd));

  if (diff === 0) return { label: 'Due today', severity: 'warning' };
  if (diff < 0) return { label: `${Math.abs(diff)}d overdue`, severity: 'danger' };
  return { label: `${diff}d`, severity: 'normal' };
}
