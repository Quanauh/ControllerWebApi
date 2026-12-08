export const routes = {
  login: '/Auth/Login',
  register: '/Auth/Register',
  home: '/Account/:accountNumber',
  overview: '/Account/:accountNumber/AccountInfo',
  history: '/Account/:accountNumber/TransactionHistory',
  transfer: '/Transaction/TransferMoney',
  deposit: '/Transaction/:accountNumber/Deposit',
  withdraw: '/Transaction/Withdraw',
} as const

export type Page = Exclude<keyof typeof routes, 'login' | 'register'>
export type Session = {
  accountNumber: string
  token: string
  canViewOtherAccounts: boolean
  canDepositToOtherAccounts: boolean
}

export function pagePath(page: Page, accountNumber: string) {
  return routes[page].replace(':accountNumber', () =>
    encodeURIComponent(accountNumber),
  )
}
