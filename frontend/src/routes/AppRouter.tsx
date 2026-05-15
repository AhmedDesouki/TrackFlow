import { createBrowserRouter, RouterProvider, Navigate } from 'react-router-dom'
import { AuthProvider } from '../auth/AuthContext'
import { ProtectedRoute } from './ProtectedRoute'
import { ShellLayout } from '../shell/ShellLayout'
import { useAuth } from '../auth/AuthContext'
import { SignInPage } from '../pages/auth/SignInPage'
import { RegisterPage } from '../pages/auth/RegisterPage'
import { DashboardStub } from '../pages/sections/DashboardStub'

function RootRedirect() {
  const { session, isLoading } = useAuth()
  if (isLoading) return null
  if (session) return <Navigate to="/dashboard" replace />
  return <Navigate to="/login" replace />
}

const router = createBrowserRouter([
  { path: '/', element: <RootRedirect /> },
  { path: '/login', element: <SignInPage /> },
  { path: '/register', element: <RegisterPage /> },
  {
    path: '/',
    element: <ProtectedRoute><ShellLayout /></ProtectedRoute>,
    children: [
      { path: 'dashboard', element: <DashboardStub /> },
    ],
  },
  // remaining section routes added in T038
])

export function AppRouter() {
  return (
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  )
}

export { ProtectedRoute, ShellLayout }
