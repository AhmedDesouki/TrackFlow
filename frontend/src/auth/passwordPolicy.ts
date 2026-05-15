export interface PasswordCheck { ok: boolean; reasons: string[] }

export function validatePassword(value: string): PasswordCheck {
  const reasons: string[] = []
  if (value.length < 10) reasons.push('Password must be at least 10 characters long.')
  if (!/[0-9]/.test(value)) reasons.push('Password must contain at least one digit.')
  if (!/[a-z]/.test(value)) reasons.push('Password must contain at least one lowercase letter.')
  return { ok: reasons.length === 0, reasons }
}
