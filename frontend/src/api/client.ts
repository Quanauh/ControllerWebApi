import { pagePath, routes, type Session } from '../routes'
import type { AccountInfo, RegisterInput, Transaction } from './types'

// Vite chuyển /api/... đến ASP.NET Core khi chạy trên máy phát triển.
// Khi triển khai, reverse proxy cũng cần chuyển đường dẫn này đến API.
const BASE_URL = '/api'

export class ApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

async function request<T>(
  path: string,
  options: RequestInit = {},
  token?: string,
): Promise<T> {
  let response: Response
  try {
    response = await fetch(`${BASE_URL}${path}`, {
      ...options,
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...options.headers,
      },
    })
  } catch {
    throw new Error('Không kết nối được API. Hãy kiểm tra backend đang chạy.')
  }

  const body: unknown = await response.json().catch(() => null)
  if (!response.ok) {
    let message = `Yêu cầu thất bại (HTTP ${response.status}).`
    if (body && typeof body === 'object') {
      if ('message' in body && typeof body.message === 'string' && body.message.trim()) {
        message = body.message
      } else if ('errors' in body && body.errors && typeof body.errors === 'object') {
        const fields = Object.entries(body.errors).flatMap(([field, issues]) =>
          Array.isArray(issues) ? issues.map(issue => `${field}: ${issue}`) : [],
        )
        if (fields.length) message = fields.join(' ')
      } else if ('detail' in body && typeof body.detail === 'string') {
        message = body.detail
      } else if ('title' in body && typeof body.title === 'string') {
        message = body.title
      }
    }
    throw new ApiError(message, response.status)
  }
  return body as T
}

export function getError(error: unknown): string {
  return error instanceof Error
    ? error.message
    : 'Đã có lỗi xảy ra. Vui lòng thử lại.'
}

export const api = {
  login: (accountNumber: string, password: string) =>
    request<Omit<Session, 'accountNumber'>>(routes.login, {
      method: 'POST',
      body: JSON.stringify({ stk: accountNumber, mk: password }),
    }),
  register: (input: RegisterInput) =>
    request<{ message: string; stk: string }>(routes.register, {
      method: 'POST',
      body: JSON.stringify(input),
    }),
  account: (token: string, accountNumber: string) =>
    request<AccountInfo>(pagePath('overview', accountNumber), {}, token),
  balance: (token: string, accountNumber: string) =>
    request<{ soDu: number }>(`${pagePath('home', accountNumber)}/Balance`, {}, token),
  history: (token: string, accountNumber: string) =>
    request<Transaction[]>(pagePath('history', accountNumber), {}, token),
  transfer: (token: string, counterAccount: string, amount: number) =>
    request(
      routes.transfer,
      {
        method: 'POST',
        body: JSON.stringify({ counterAccount, amount }),
      },
      token,
    ),
  deposit: (token: string, accountNumber: string, amount: number) =>
    request(
      pagePath('deposit', accountNumber),
      {
        method: 'POST',
        body: JSON.stringify({ amount }),
      },
      token,
    ),
  withdraw: (token: string, amount: number) =>
    request(
      routes.withdraw,
      {
        method: 'POST',
        body: JSON.stringify({ amount }),
      },
      token,
    ),
}
