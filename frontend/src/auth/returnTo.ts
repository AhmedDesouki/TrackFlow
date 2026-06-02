const ALLOW = ['dashboard', 'time-tracker', 'projects', 'reports', 'team', 'notifications'] as const

export function validateReturnTo(raw: string | null): string {
  if (raw == null) return '/dashboard'
  if (raw === '') return '/dashboard'
  if (raw[0] !== '/') return '/dashboard'
  if (raw.startsWith('//')) return '/dashboard'
  if (raw.includes(':')) return '/dashboard'
  const firstSegment = raw.split('/')[1]
  if (!(ALLOW as readonly string[]).includes(firstSegment)) return '/dashboard'
  return raw
}
