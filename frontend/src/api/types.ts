export type AccountInfo = {
  accountNumber: string
  fullName: string | null
  phone: string | null
  email: string | null
  dateOfBirth: string | null
  address: string | null
  balance: number
}

export type Transaction = {
  transactionId: number
  accountNumber: string
  counterAccount: string | null
  transactionType: string
  amount: number
  balanceBefore: number
  balanceAfter: number
  transactionDate: string
  direction: string
}

export type RegisterInput = {
  name: string
  phone: string
  email: string
  dateOfBirth: string
  address: string
  accountNumber: string
  password: string
}
