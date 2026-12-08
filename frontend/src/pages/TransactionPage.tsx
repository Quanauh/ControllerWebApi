import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import {
  ArrowDownLeft,
  ArrowLeft,
  ArrowRight,
  ArrowUpRight,
  Send,
  Wallet,
} from 'lucide-react'
import { BalanceAmount } from '../components/BalanceAmount'
import { AccountPicker } from '../components/AccountPicker'
import { useDashboardData, type TransactionKind } from './dashboardData'

export function TransactionPage({ kind }: { kind: TransactionKind }) {
  const {
    accountNumber,
    balance,
    ownAccount,
    canViewOtherAccounts,
    canDepositToOtherAccounts,
    load,
    refreshing,
    runTransaction,
  } = useDashboardData()
  const [choosingRecipient, setChoosingRecipient] = useState(false)
  const [amount, setAmount] = useState('')
  const [counterAccount, setCounterAccount] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const title = {
    transfer: 'Chuyển tiền',
    deposit: 'Nạp tiền',
    withdraw: 'Rút tiền',
  }[kind]

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    const parsed = Number(amount)
    if (
      !/^\d+$/.test(amount) ||
      !Number.isSafeInteger(parsed) ||
      parsed <= 0
    ) {
      setError('Số tiền phải là số nguyên dương hợp lệ.')
      return
    }
    if (kind !== 'deposit' && balance !== null && parsed > balance) {
      setError('Số tiền vượt quá số dư hiện có.')
      return
    }
    if (kind === 'transfer' && counterAccount.trim() === accountNumber) {
      setError('Không thể chuyển tiền cho chính tài khoản này.')
      return
    }
    setBusy(true)
    try {
      await runTransaction(kind, parsed, counterAccount.trim())
      setAmount('')
    } catch {
      /* Dashboard hiển thị lỗi API. */
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <div className="page-intro">
        <div>
          <span className="eyebrow">GIAO DỊCH TÀI KHOẢN</span>
          <h1>{title}</h1>
          <p>
            {kind === 'transfer'
              ? 'Chuyển tiền đến một tài khoản khác.'
              : kind === 'deposit'
                ? `Nạp tiền vào tài khoản ${accountNumber}.`
                : 'Rút tiền từ số dư hiện có.'}
          </p>
        </div>
      </div>
      <div className="form-layout">
        <section className="transaction-form-card">
          <Link
            className="back-button"
            to="/"
          >
            <ArrowLeft size={18} /> Quay lại trang chủ
          </Link>
          <div className="form-card-title">
            <span className="action-icon blue">
              {kind === 'transfer' ? (
                <Send size={23} />
              ) : kind === 'deposit' ? (
                <ArrowDownLeft size={23} />
              ) : (
                <ArrowUpRight size={23} />
              )}
            </span>
            <div>
              <h2>Thông tin {title.toLowerCase()}</h2>
              <p>Vui lòng kiểm tra kỹ thông tin trước khi xác nhận.</p>
            </div>
          </div>
          {error && (
            <div className="alert error" role="alert">
              {error}
            </div>
          )}
          {kind === 'deposit' && canDepositToOtherAccounts && (
            <button
              type="button"
              className="button subtle recipient-switch"
              disabled={busy}
              onClick={() => setChoosingRecipient(!choosingRecipient)}
            >
              {choosingRecipient
                ? 'Giữ tài khoản hiện tại'
                : 'Đổi tài khoản nhận'}
            </button>
          )}
          {choosingRecipient ? (
            <AccountPicker
              page="deposit"
              onSelect={() => setChoosingRecipient(false)}
            />
          ) : (
            <form className="form-stack" onSubmit={submit}>
              {kind === 'transfer' && (
                <label>
                  Số tài khoản nhận
                  <input
                    required
                    value={counterAccount}
                    onChange={(event) =>
                      setCounterAccount(event.target.value)
                    }
                    placeholder="Nhập số tài khoản người nhận"
                  />
                </label>
              )}
              <label>
                Số tiền (VND)
                <input
                  required
                  inputMode="numeric"
                  pattern="[0-9]+"
                  value={amount}
                  onChange={(event) => setAmount(event.target.value)}
                  placeholder="Ví dụ: 500000"
                />
                <span className="field-hint">
                  Nhập số nguyên dương, không dùng dấu chấm hoặc dấu phẩy.
                </span>
              </label>
              <div className="form-summary">
                <span>Tài khoản {kind === 'deposit' ? 'nhận' : 'nguồn'}</span>
                <strong>{accountNumber}</strong>
              </div>
              <button className="button primary full" disabled={busy}>
                {busy ? 'Đang xử lý...' : `Xác nhận ${title.toLowerCase()}`}
                <ArrowRight size={18} />
              </button>
            </form>
          )}
        </section>
        {(ownAccount || canViewOtherAccounts) && (
          <aside className="balance-aside">
            <span className="aside-icon">
              <Wallet size={22} />
            </span>
            <span>Số dư tài khoản {accountNumber}</span>
            {balance !== null ? (
              <BalanceAmount balance={balance} />
            ) : (
              <button className="button subtle" disabled={refreshing} onClick={() => void load()}>
                {refreshing ? 'Đang tải...' : 'Xem số dư'}
              </button>
            )}
          </aside>
        )}
      </div>
    </>
  )
}
