import { createBrowserRouter, RouterProvider, Navigate } from 'react-router-dom'
import { AuthProvider } from '../auth/AuthContext'
import { ProtectedRoute } from './ProtectedRoute'
import { ShellLayout } from '../shell/ShellLayout'
import { useAuth } from '../auth/AuthContext'

function RootRedirect() {
  const { session, isLoading } = useAuth()
  if (isLoading) return null
  if (session) return <Navigate to="/dashboard" replace />
  return <Navigate to="/login" replace />
}

const router = createBrowserRouter([
  { path: '/', element: <RootRedirect /> },
  // user-story phases will add /login, /register, the six section routes, and the catch-all here
])

export function AppRouter() {
  return (
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  )
}

export { ProtectedRoute, ShellLayout }
