import { RefreshCw } from 'lucide-react'
import { TransactionList } from '../components/TransactionList'
import { useDashboardData } from './dashboardData'

export function HistoryPage() {
  const { transactions, refreshing, load } = useDashboardData()
  return (
    <>
      <div className="page-intro">
        <div>
          <span className="eyebrow">LỊCH SỬ TÀI KHOẢN</span>
          <h1>Lịch sử giao dịch</h1>
          <p>Theo dõi các khoản tiền vào và ra của tài khoản.</p>
        </div>
        <button
          className="button subtle"
          onClick={() => void load()}
          disabled={refreshing}
        >
          <RefreshCw size={17} className={refreshing ? 'spin' : ''} /> Làm mới
        </button>
      </div>
      <section className="history-card full-history">
        <div className="card-heading">
          <h2>Tất cả giao dịch</h2>
          <span className="count-pill">{transactions.length} giao dịch</span>
        </div>
        <TransactionList transactions={transactions} />
      </section>
    </>
  )
}
