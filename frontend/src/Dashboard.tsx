import { useCallback, useEffect, useRef, useState } from 'react'
import {
  matchPath,
  NavLink,
  Outlet,
  useLocation,
  useNavigate,
} from 'react-router-dom'
import {
  ArrowDownLeft,
  ArrowUpRight,
  Check,
  CreditCard,
  History,
  LayoutDashboard,
  LogOut,
  Menu,
  RefreshCw,
  Send,
  ShieldCheck,
  X,
} from 'lucide-react'
import { api, ApiError, getError } from './api/client'
import type { AccountInfo, Transaction } from './api/types'
import { Brand } from './components/Brand'
import type { DashboardData } from './pages/dashboardData'
import { pagePath, routes, type Page, type Session } from './routes'

const navigation: {
  page: Page
  label: string
  Icon: typeof LayoutDashboard
}[] = [
  { page: 'home', label: 'Trang chủ tài khoản', Icon: LayoutDashboard },
  { page: 'overview', label: 'Thông tin tài khoản', Icon: CreditCard },
  { page: 'history', label: 'Lịch sử giao dịch', Icon: History },
  { page: 'transfer', label: 'Chuyển tiền', Icon: Send },
  { page: 'deposit', label: 'Nạp tiền', Icon: ArrowDownLeft },
  { page: 'withdraw', label: 'Rút tiền', Icon: ArrowUpRight },
]

export function Dashboard({
  target,
  session,
  logout,
}: {
  target: string
  session: Session
  logout: (reason?: string) => void
}) {
  const navigate = useNavigate()
  const ownAccount = target === session.accountNumber
  const mounted = useRef(false)
  const { pathname, state } = useLocation()
  const current = navigation.find((item) =>
    matchPath(routes[item.page], pathname),
  )
  const [menuOpen, setMenuOpen] = useState(false)
  const [account, setAccount] = useState<AccountInfo | null>(null)
  const [balance, setBalance] = useState<number | null>(null)
  const [transactions, setTransactions] = useState<Transaction[]>([])
  const view = current?.page
  const isReadPage = view === 'overview' || view === 'history'
  const [loading, setLoading] = useState(isReadPage)
  const [refreshing, setRefreshing] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState(
    typeof state?.notice === 'string' ? state.notice : '',
  )
  const initialReadStarted = useRef(false)

  const load = useCallback(async () => {
    setError('')
    setRefreshing(true)
    try {
      if (view === 'history') {
        const items = await api.history(session.token, target)
        if (mounted.current) setTransactions(items)
      } else if (view === 'overview') {
        const info = await api.account(session.token, target)
        if (mounted.current) setAccount(info)
      } else {
        const result = await api.balance(session.token, target)
        if (mounted.current) setBalance(result.soDu)
      }
    } catch (cause) {
      if (!mounted.current) return
      if (cause instanceof ApiError && cause.status === 401) logout(getError(cause))
      else setError(getError(cause))
    } finally {
      if (mounted.current) {
        setLoading(false)
        setRefreshing(false)
      }
    }
  }, [view, session.token, logout, target])

  useEffect(() => {
    mounted.current = true
    if (isReadPage && !initialReadStarted.current) {
      initialReadStarted.current = true
      void load()
    }
    return () => {
      mounted.current = false
    }
  }, [isReadPage, load])

  async function runTransaction(
    kind: 'transfer' | 'deposit' | 'withdraw',
    amount: number,
    counterAccount?: string,
  ) {
    setError('')
    setNotice('')
    try {
      if (kind === 'transfer')
        await api.transfer(session.token, counterAccount!, amount)
      if (kind === 'deposit') await api.deposit(session.token, target, amount)
      if (kind === 'withdraw') await api.withdraw(session.token, amount)
      if (!mounted.current) return
      const message =
        kind === 'transfer'
          ? 'Chuyển tiền thành công.'
          : kind === 'deposit'
            ? `Đã nạp tiền vào tài khoản ${target}.`
            : 'Rút tiền thành công.'
      navigate(pagePath('home', session.accountNumber), {
        replace: true,
        state: { notice: message },
      })
    } catch (cause) {
      if (!mounted.current) return
      if (cause instanceof ApiError && cause.status === 401) logout(getError(cause))
      else setError(getError(cause))
      throw cause
    }
  }

  const displayName =
    (ownAccount && account?.fullName?.trim()) || session.accountNumber

  return (
    <div className="app-shell">
      <div
        className={`sidebar-scrim ${menuOpen ? 'shown' : ''}`}
        onClick={() => setMenuOpen(false)}
      />
      <aside className={`sidebar ${menuOpen ? 'open' : ''}`}>
        <div className="sidebar-head">
          <Brand />
          <button
            className="icon-button mobile-only"
            aria-label="Đóng menu"
            onClick={() => setMenuOpen(false)}
          >
            <X size={22} />
          </button>
        </div>
        <span className="sidebar-label">KHÔNG GIAN CỦA BẠN</span>
        <nav aria-label="Điều hướng chính" className="side-nav">
          {navigation.map(({ page: itemPage, label, Icon }) => (
            <NavLink
              to={pagePath(itemPage,
                itemPage === 'deposit' && session.canDepositToOtherAccounts
                  ? target
                  : session.accountNumber,
              )}
              className={current?.page === itemPage ? 'active' : ''}
              key={itemPage}
              onClick={() => setMenuOpen(false)}
            >
              <Icon size={19} />
              <span>{label}</span>
            </NavLink>
          ))}
        </nav>
        <div className="sidebar-bottom">
          <div className="help-card">
            <ShieldCheck size={22} />
            <strong>Giao dịch an toàn</strong>
            <span>Hệ thống kiểm tra quyền truy cập cho từng thao tác.</span>
          </div>
          <button
            className="logout-button"
            onClick={() => {
              logout()
              navigate(routes.login, { replace: true })
            }}
          >
            <LogOut size={19} /> Đăng xuất
          </button>
        </div>
      </aside>
      <div className="main-area">
        <header className="topbar">
          <button
            className="icon-button mobile-only"
            aria-label="Mở menu"
            onClick={() => setMenuOpen(true)}
          >
            <Menu size={22} />
          </button>
          <div className="breadcrumbs">
            Trang chủ <span>/</span> <strong>{current?.label}</strong>
          </div>
          <div className="topbar-right">
            <span className="secure-label">
              <ShieldCheck size={17} /> Đã đăng nhập
            </span>
            <span
              className="avatar"
              aria-label={`Tài khoản ${session.accountNumber}`}
            >
              {displayName.charAt(0).toUpperCase()}
            </span>
          </div>
        </header>
        <main className="content">
          {error && (
            <div className="alert error" role="alert">
              {error}
              <button
                className="alert-close"
                aria-label="Đóng thông báo"
                onClick={() => setError('')}
              >
                <X size={16} />
              </button>
            </div>
          )}
          {notice && (
            <div className="alert success" role="status">
              <Check size={18} />
              {notice}
              <button
                className="alert-close"
                aria-label="Đóng thông báo"
                onClick={() => setNotice('')}
              >
                <X size={16} />
              </button>
            </div>
          )}
          {loading ? (
            <div className="loading-state">
              <RefreshCw className="spin" size={28} /> Đang tải dữ liệu tài
              khoản...
            </div>
          ) : (
            <Outlet
              context={
                {
                  accountNumber: target,
                  ownAccount,
                  canViewOtherAccounts: session.canViewOtherAccounts,
                  canDepositToOtherAccounts:
                    session.canDepositToOtherAccounts,
                  account,
                  balance,
                  transactions,
                  load,
                  refreshing,
                  runTransaction,
                } satisfies DashboardData
              }
            />
          )}
        </main>
        <footer className="app-footer">
          © HuanBank <span>Giao diện kết nối với HuanBank API</span>
        </footer>
      </div>
    </div>
  )
}
