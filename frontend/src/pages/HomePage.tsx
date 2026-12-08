import { ArrowDownLeft, ArrowRight, ArrowUpRight, CreditCard, History, Send } from 'lucide-react'
import { Link } from 'react-router-dom'
import { pagePath } from '../routes'
import { useDashboardData } from './dashboardData'

const actions = [
  { page: 'overview', label: 'Xem thông tin tài khoản', Icon: CreditCard, color: 'blue' },
  { page: 'history', label: 'Xem lịch sử giao dịch', Icon: History, color: 'green' },
  { page: 'transfer', label: 'Chuyển tiền', Icon: Send, color: 'blue' },
  { page: 'deposit', label: 'Nạp tiền', Icon: ArrowDownLeft, color: 'green' },
  { page: 'withdraw', label: 'Rút tiền', Icon: ArrowUpRight, color: 'orange' },
] as const

export function HomePage() {
  const { accountNumber } = useDashboardData()
  return (
    <>
      <div className="page-intro">
        <div>
          <h1>Trang chủ tài khoản</h1>
          <p>Số tài khoản {accountNumber}</p>
        </div>
      </div>
      <div className="action-grid">
        {actions.map(({ page, label, Icon, color }) => (
          <Link key={page} to={pagePath(page, accountNumber)}>
            <span className={`action-icon ${color}`}><Icon size={22} /></span>
            <strong>{label}</strong>
            <ArrowRight className="action-arrow" size={18} />
          </Link>
        ))}
      </div>
    </>
  )
}
