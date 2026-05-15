import { useState } from 'react'
import { useNavigate, useSearchParams, Link } from 'react-router-dom'
import { useAuth } from '../../auth/AuthContext'
import { validateReturnTo } from '../../auth/returnTo'
import { validatePassword } from '../../auth/passwordPolicy'

export function RegisterPage() {
  const { register } = useAuth()
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<null | 'duplicate' | 'transport' | 'validation'>(null)
  const passwordCheck = validatePassword(password)

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault()
    setSubmitting(true)
    setError(null)
    const result = await register(email, password)
    setSubmitting(false)
    if (result.kind === 'ok') {
      navigate(validateReturnTo(params.get('returnTo')), { replace: true })
      return
    }
    if (result.kind === 'validation') {
      if (result.status === 409) setError('duplicate')
      else setError('validation')
    } else if (result.kind === 'transport') {
      setError('transport')
    }
  }

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-50 dark:bg-slate-950">
      <div className="w-full max-w-md p-8 bg-white dark:bg-slate-900 rounded-2xl shadow-sm border border-slate-200 dark:border-slate-800">
        <h1
          className="text-2xl font-bold text-slate-900 dark:text-slate-100 mb-6"
          style={{ fontFamily: "'Space Grotesk', sans-serif" }}
        >
          Create your TrackFlow account.
        </h1>

        {error === 'duplicate' && (
          <div role="alert" className="mb-4 px-4 py-3 rounded-lg bg-amber-50 dark:bg-amber-950 text-amber-700 dark:text-amber-300 text-sm">
            An account with that email already exists. Try signing in instead.{' '}
            <Link to="/login" className="font-medium underline">Sign in instead.</Link>
          </div>
        )}
        {error === 'validation' && (
          <div role="alert" className="mb-4 px-4 py-3 rounded-lg bg-red-50 dark:bg-red-950 text-red-700 dark:text-red-300 text-sm">
            Please fix the highlighted fields.
          </div>
        )}
        {error === 'transport' && (
          <div role="alert" className="mb-4 px-4 py-3 rounded-lg bg-amber-50 dark:bg-amber-950 text-amber-700 dark:text-amber-300 text-sm">
            We couldn't reach TrackFlow. Please try again.
          </div>
        )}

        <form onSubmit={onSubmit} className="space-y-4">
          <div>
            <label htmlFor="email" className="block text-sm font-medium text-slate-700 dark:text-slate-300 mb-1" style={{ fontFamily: 'Inter, sans-serif' }}>
              Email
            </label>
            <input
              id="email"
              type="email"
              required
              value={email}
              onChange={e => setEmail(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 text-slate-900 dark:text-slate-100 focus:outline-none focus:ring-2 focus:ring-violet-500"
            />
          </div>
          <div>
            <label htmlFor="password" className="block text-sm font-medium text-slate-700 dark:text-slate-300 mb-1" style={{ fontFamily: 'Inter, sans-serif' }}>
              Password
            </label>
            <input
              id="password"
              type="password"
              required
              value={password}
              onChange={e => setPassword(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 text-slate-900 dark:text-slate-100 focus:outline-none focus:ring-2 focus:ring-violet-500"
            />
            {password !== '' && passwordCheck.reasons.length > 0 && (
              <ul className="mt-2 space-y-1">
                {passwordCheck.reasons.map((reason, i) => (
                  <li key={i} className="text-xs text-red-600 dark:text-red-400" style={{ fontFamily: 'Inter, sans-serif' }}>
                    {reason}
                  </li>
                ))}
              </ul>
            )}
          </div>
          <button
            type="submit"
            disabled={submitting || email === '' || !passwordCheck.ok}
            className="w-full py-2 px-4 rounded-lg bg-violet-600 hover:bg-violet-700 text-white font-medium disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
            style={{ fontFamily: 'Inter, sans-serif' }}
          >
            {submitting ? 'Creating account…' : 'Create account'}
          </button>
        </form>

        <p className="mt-4 text-sm text-slate-600 dark:text-slate-400 text-center" style={{ fontFamily: 'Inter, sans-serif' }}>
          <Link to="/login" className="text-violet-600 hover:text-violet-700 font-medium">
            Already have an account? Sign in.
          </Link>
        </p>
      </div>
    </div>
  )
}
