import { useState } from 'react'
import { Eye, EyeOff } from 'lucide-react'
import { formatMoney } from '../formatMoney'

export function BalanceAmount({ balance }: { balance: number }) {
  const [visible, setVisible] = useState(false)
  const label = visible ? 'Ẩn số dư' : 'Hiện số dư'

  return (
    <div className="balance-amount">
      <strong aria-live="polite">
        {visible ? formatMoney(balance) : '*********'}
      </strong>
      <button
        type="button"
        className="balance-toggle"
        aria-label={label}
        title={label}
        onClick={() => setVisible((previous) => !previous)}
      >
        {visible ? <EyeOff size={20} /> : <Eye size={20} />}
      </button>
    </div>
  )
}
