import { useEffect } from 'react'
import { Navigate, Outlet, createBrowserRouter, RouterProvider, useLocation } from 'react-router-dom'
import { PortalLayout } from '../layouts/PortalLayout'
import { LoginPage } from '../pages/LoginPage'
import { RegisterPage } from '../pages/RegisterPage'
import { DashboardPage } from '../pages/DashboardPage'
import { LeadsPage, RiskPage } from '../pages/CrmPages'
import '../app/i18n-crm'
import { AttendancePage, AwardsPage, CoursesPage, GradesPage, GroupsPage, NotificationsPage, SchedulePage } from '../pages/DataPages'
import { api } from '../services/api'
import { setReady, setUser, useAppDispatch, useAppSelector } from '../store'

function SessionBootstrap() { const dispatch = useAppDispatch(); const ready = useAppSelector(x => x.auth.ready); useEffect(() => { if (!ready) api.restoreSession().then(x => x ? dispatch(setUser(x)) : dispatch(setReady())).catch(() => dispatch(setReady())) }, [dispatch, ready]); return <Outlet /> }
function Protected() { const { user, ready } = useAppSelector(x => x.auth); const location = useLocation(); if (!ready) return <div className="state">Загрузка сессии…</div>; return user ? <Outlet /> : <Navigate to="/login" state={{ from: location.pathname }} replace /> }
const router = createBrowserRouter([{ element: <SessionBootstrap />, children: [{ path: '/login', element: <LoginPage /> }, { path: '/register', element: <RegisterPage /> }, { element: <Protected />, children: [{ element: <PortalLayout />, children: [{ index: true, element: <DashboardPage /> }, { path: 'schedule', element: <SchedulePage /> }, { path: 'attendance', element: <AttendancePage /> }, { path: 'grades', element: <GradesPage /> }, { path: 'courses', element: <CoursesPage /> }, { path: 'awards', element: <AwardsPage /> }, { path: 'notifications', element: <NotificationsPage /> }, { path: 'groups', element: <GroupsPage /> }, { path: 'leads', element: <LeadsPage /> }, { path: 'risk', element: <RiskPage /> }] }] }] }, { path: '*', element: <Navigate to="/" replace /> }])
export function App() { return <RouterProvider router={router} /> }
