import { useOutletContext } from 'react-router-dom'
import type { AccountInfo, Transaction } from '../api/types'

export type TransactionKind = 'transfer' | 'deposit' | 'withdraw'
export type DashboardData = {
  accountNumber: string
  ownAccount: boolean
  canViewOtherAccounts: boolean
  canDepositToOtherAccounts: boolean
  account: AccountInfo | null
  balance: number | null
  transactions: Transaction[]
  refreshing: boolean
  load: () => Promise<void>
  runTransaction: (
    kind: TransactionKind,
    amount: number,
    counterAccount?: string,
  ) => Promise<void>
}

export function useDashboardData() {
  return useOutletContext<DashboardData>()
}
