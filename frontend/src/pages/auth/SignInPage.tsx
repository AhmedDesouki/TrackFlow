import { useState } from 'react'
import { useNavigate, useSearchParams, Link } from 'react-router-dom'
import { useAuth } from '../../auth/AuthContext'
import { validateReturnTo } from '../../auth/returnTo'

export function SignInPage() {
  const { signIn } = useAuth()
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<null | 'credential' | 'transport'>(null)

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault()
    setSubmitting(true)
    setError(null)
    const result = await signIn(email, password)
    setSubmitting(false)
    if (result.kind === 'ok') {
      const target = validateReturnTo(params.get('returnTo'))
      navigate(target, { replace: true })
      return
    }
    if (result.kind === 'credential') setError('credential')
    else setError('transport')
  }

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-50 dark:bg-slate-950">
      <div className="w-full max-w-md p-8 bg-white dark:bg-slate-900 rounded-2xl shadow-sm border border-slate-200 dark:border-slate-800">
        <h1
          className="text-2xl font-bold text-slate-900 dark:text-slate-100 mb-6"
          style={{ fontFamily: "'Space Grotesk', sans-serif" }}
        >
          Sign in to TrackFlow
        </h1>

        {error === 'credential' && (
          <div role="alert" className="mb-4 px-4 py-3 rounded-lg bg-red-50 dark:bg-red-950 text-red-700 dark:text-red-300 text-sm">
            Incorrect email or password.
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
          </div>
          <button
            type="submit"
            disabled={submitting}
            className="w-full py-2 px-4 rounded-lg bg-violet-600 hover:bg-violet-700 text-white font-medium disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
            style={{ fontFamily: 'Inter, sans-serif' }}
          >
            {submitting ? 'Signing in…' : 'Sign in'}
          </button>
        </form>

        <p className="mt-4 text-sm text-slate-600 dark:text-slate-400 text-center" style={{ fontFamily: 'Inter, sans-serif' }}>
          <Link to="/register" className="text-violet-600 hover:text-violet-700 font-medium">
            Create account
          </Link>
        </p>
      </div>
    </div>
  )
}
