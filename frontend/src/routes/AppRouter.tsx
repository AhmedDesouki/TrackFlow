import { createBrowserRouter, RouterProvider, Navigate } from 'react-router-dom'
import { AuthProvider } from '../auth/AuthContext'
import { ProtectedRoute } from './ProtectedRoute'
import { ShellLayout } from '../shell/ShellLayout'
import { useAuth } from '../auth/AuthContext'
import { SignInPage } from '../pages/auth/SignInPage'
import { RegisterPage } from '../pages/auth/RegisterPage'
import { DashboardPage } from '../pages/dashboard/DashboardPage'
import { TimeTrackerPage } from '../pages/sections/TimeTrackerPage'
import { ProjectsAndClientsPage } from '../pages/projects-and-clients/ProjectsAndClientsPage'
import { ReportsStub } from '../pages/sections/ReportsStub'
import { TeamStub } from '../pages/sections/TeamStub'
import { NotificationsStub } from '../pages/sections/NotificationsStub'
import { NotFoundStub } from '../pages/NotFoundStub'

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
      { path: 'dashboard',     element: <DashboardPage /> },
      { path: 'time-tracker',  element: <TimeTrackerPage /> },
      { path: 'projects',      element: <ProjectsAndClientsPage /> },
      { path: 'reports',       element: <ReportsStub /> },
      { path: 'team',          element: <TeamStub /> },
      { path: 'notifications', element: <NotificationsStub /> },
      { path: '*',             element: <NotFoundStub /> },
    ],
  },
])

export function AppRouter() {
  return (
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  )
}

export { ProtectedRoute, ShellLayout }
