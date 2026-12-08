import { Link } from 'react-router-dom'
import { Check, CreditCard, RefreshCw, Wallet } from 'lucide-react'
import { BalanceAmount } from '../components/BalanceAmount'
import { AccountPicker } from '../components/AccountPicker'
import { pagePath } from '../routes'
import { useDashboardData } from './dashboardData'

export function OverviewPage() {
  const {
    accountNumber,
    ownAccount,
    canViewOtherAccounts,
    canDepositToOtherAccounts,
    account,
    refreshing,
    load,
  } = useDashboardData()
  return (
    <>
      <div className="page-intro">
        <div>
          <h1>Thông tin tài khoản</h1>
          <p>Số tài khoản {accountNumber}</p>
        </div>
        <button
          className="button subtle"
          onClick={() => void load()}
          disabled={refreshing}
        >
          <RefreshCw size={17} className={refreshing ? 'spin' : ''} /> Làm mới
        </button>
      </div>
      {canViewOtherAccounts && <AccountPicker page="overview" />}
      {account && (
        <div className="overview-grid">
          <section className="balance-card">
            <div className="balance-top">
              <span>Số dư khả dụng</span>
              <Wallet size={23} />
            </div>
            <BalanceAmount balance={account.balance} />
            <div className="balance-bottom">
              <div>
                <span>SỐ TÀI KHOẢN</span>
                <b>{accountNumber}</b>
              </div>
              <CreditCard size={28} />
            </div>
          </section>
          <section className="account-card">
            <div className="card-heading">
              <h2>Thông tin tài khoản</h2>
              <span className="verified">
                <Check size={15} /> Đã xác thực
              </span>
            </div>
            <div className="account-facts">
              <div>
                <span>Chủ tài khoản</span>
                <strong>{account?.fullName || '—'}</strong>
              </div>
              <div>
                <span>Số điện thoại</span>
                <strong>{account?.phone || '—'}</strong>
              </div>
              <div>
                <span>Email</span>
                <strong>{account?.email || '—'}</strong>
              </div>
            </div>
          </section>
        </div>
      )}
      {!ownAccount && canDepositToOtherAccounts && (
        <Link
          className="button primary"
          to={pagePath('deposit', accountNumber)}
        >
          Nạp tiền vào tài khoản {accountNumber}
        </Link>
      )}
    </>
  )
}
