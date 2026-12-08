import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { pagePath } from '../routes'

export function AccountPicker({
  page,
  onSelect,
}: {
  page: 'overview' | 'deposit'
  onSelect?: () => void
}) {
  const navigate = useNavigate()
  const [number, setNumber] = useState('')
  const target = number.trim()

  function select(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!target) return
    navigate(pagePath(page, target))
    onSelect?.()
  }

  return (
    <form className="form-stack account-picker" onSubmit={select}>
      <label>
        {page === 'deposit' ? 'Số tài khoản nhận' : 'Số tài khoản cần xem'}
        <input
          required
          value={number}
          onChange={(event) => setNumber(event.target.value)}
        />
      </label>
      <button type="submit" className="button subtle" disabled={!target}>
        {page === 'deposit' ? 'Chọn tài khoản nhận' : 'Xem thông tin'}
      </button>
    </form>
  )
}
