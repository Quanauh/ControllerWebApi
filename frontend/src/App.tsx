import { useCallback, useState } from 'react'
import {
  Navigate,
  Route,
  Routes,
  matchPath,
  useLocation,
  useNavigate,
  useParams,
} from 'react-router-dom'
import { Dashboard } from './Dashboard'
import { AuthPage } from './pages/AuthPage'
import { HistoryPage } from './pages/HistoryPage'
import { HomePage } from './pages/HomePage'
import { OverviewPage } from './pages/OverviewPage'
import { TransactionPage } from './pages/TransactionPage'
import { pagePath, routes, type Session } from './routes'
import './App.css'

function AccountLayout({
  session,
  logout,
}: {
  session: Session | null
  logout: (reason?: string) => void
}) {
  const { pathname, key } = useLocation()
  const { accountNumber } = useParams()
  if (!session) {
    return <Navigate to={routes.login} replace />
  }
  const target = accountNumber ?? session.accountNumber
  const allowedOther =
    (session.canViewOtherAccounts && matchPath(routes.overview, pathname)) ||
    (session.canDepositToOtherAccounts && matchPath(routes.deposit, pathname))
  if (target !== session.accountNumber && !allowedOther) {
    return (
      <Navigate to={pagePath('home', session.accountNumber)} replace />
    )
  }
  return (
    <Dashboard
      key={key}
      target={target}
      session={session}
      logout={logout}
    />
  )
}

export default function App() {
  const [session, setSession] = useState<Session | null>(null)
  const [logoutReason, setLogoutReason] = useState('')
  const logout = useCallback((reason = '') => {
    setLogoutReason(reason)
    setSession(null)
  }, [])
  const navigate = useNavigate()
  const home = session
    ? pagePath('home', session.accountNumber)
    : routes.login

  function login(next: Session) {
    setLogoutReason('')
    setSession(next)
    navigate(pagePath('home', next.accountNumber), {
      replace: true,
    })
  }

  return (
    <Routes>
      <Route
        path={routes.login}
        element={
          session ? (
            <Navigate to={home} replace />
          ) : (
            <AuthPage key="login" initialError={logoutReason} register={false} onLogin={login} />
          )
        }
      />
      <Route
        path={routes.register}
        element={
          session ? (
            <Navigate to={home} replace />
          ) : (
            <AuthPage key="register" register onLogin={login} />
          )
        }
      />
      <Route element={<AccountLayout session={session} logout={logout} />}>
        <Route path={routes.home} element={<HomePage />} />
        <Route path={routes.overview} element={<OverviewPage />} />
        <Route path={routes.history} element={<HistoryPage />} />
        <Route
          path={routes.transfer}
          element={<TransactionPage key="transfer" kind="transfer" />}
        />
        <Route
          path={routes.deposit}
          element={<TransactionPage key="deposit" kind="deposit" />}
        />
        <Route
          path={routes.withdraw}
          element={<TransactionPage key="withdraw" kind="withdraw" />}
        />
      </Route>
      <Route path="*" element={<Navigate to={home} replace />} />
    </Routes>
  )
}
