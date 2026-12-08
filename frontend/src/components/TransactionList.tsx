import { ArrowDownLeft, ArrowUpRight, History } from 'lucide-react'
import type { Transaction } from '../api/types'
import { formatMoney } from '../formatMoney'

const formatDate = (value: string) =>
  new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
    timeStyle: 'short',
  }).format(new Date(value))
const transactionLabels: Record<string, string> = {
  TRANSFER_OUT: 'Chuyển tiền',
  TRANSFER_IN: 'Nhận tiền',
  DEPOSIT: 'Nạp tiền',
  WITHDRAW: 'Rút tiền',
}

export function TransactionList({
  transactions,
  compact = false,
}: {
  transactions: Transaction[]
  compact?: boolean
}) {
  if (transactions.length === 0)
    return (
      <div className="empty-state">
        <History size={30} />
        <strong>Chưa có giao dịch</strong>
        <span>Các giao dịch của bạn sẽ xuất hiện tại đây.</span>
      </div>
    )
  return (
    <div className="transaction-list">
      {(compact ? transactions.slice(-5).reverse() : transactions).map(
        (transaction) => {
          // Backend trả mã loại giao dịch và mô tả direction bằng tiếng Việt.
          const outgoing =
            transaction.transactionType === 'TRANSFER_OUT' ||
            transaction.transactionType === 'WITHDRAW'
          return (
            <div
              className="transaction-row"
              key={transaction.transactionId}
            >
              <span
                className={`transaction-icon ${
                  outgoing ? 'outgoing' : 'incoming'
                }`}
              >
                {outgoing ? (
                  <ArrowUpRight size={20} />
                ) : (
                  <ArrowDownLeft size={20} />
                )}
              </span>
              <div className="transaction-detail">
                <strong>
                  {transactionLabels[transaction.transactionType] ||
                    transaction.direction ||
                    'Giao dịch'}
                </strong>
                <span>
                  {transaction.counterAccount
                    ? `Tài khoản ${transaction.counterAccount} · `
                    : ''}
                  {formatDate(transaction.transactionDate)}
                </span>
              </div>
              <strong
                className={`transaction-amount ${outgoing ? 'negative' : ''}`}
              >
                {outgoing ? '−' : '+'}
                {formatMoney(transaction.amount)}
              </strong>
            </div>
          )
        },
      )}
    </div>
  )
}
