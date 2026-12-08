import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { ArrowRight, Check, Eye, EyeOff, ShieldCheck } from 'lucide-react'
import { api, getError } from '../api/client'
import { Brand } from '../components/Brand'
import { routes, type Session } from '../routes'

export function AuthPage({
  register,
  initialError = '',
  onLogin,
}: {
  initialError?: string
  register: boolean
  onLogin: (session: Session) => void
}) {
  const navigate = useNavigate()
  const { state } = useLocation()
  const [accountNumber, setAccountNumber] = useState<string>(
    register ? '' : (state?.registeredAccount ?? ''),
  )
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState(initialError)
  const notice =
    !register && state?.registeredAccount
      ? 'Tạo tài khoản thành công. Hãy đăng nhập để tiếp tục.'
      : ''

  async function login(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const result = await api.login(accountNumber.trim(), password)
      onLogin({ ...result, accountNumber: accountNumber.trim() })
    } catch (cause) {
      setError(getError(cause))
    } finally {
      setBusy(false)
    }
  }

  async function createAccount(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setBusy(true)
    const fields = new FormData(event.currentTarget)
    try {
      await api.register({
        name: String(fields.get('name')).trim(),
        phone: String(fields.get('phone')).trim(),
        email: String(fields.get('email')).trim(),
        // Đổi yyyy-MM-dd từ input date sang dd/MM/yyyy theo yêu cầu của API.
        dateOfBirth: String(fields.get('dateOfBirth'))
          .split('-')
          .reverse()
          .join('/'),
        address: String(fields.get('address')).trim(),
        accountNumber: String(fields.get('accountNumber')).trim(),
        password: String(fields.get('password')),
      })
      navigate(routes.login, {
        replace: true,
        state: {
          from: state?.from,
          registeredAccount: String(fields.get('accountNumber')).trim(),
        },
      })
    } catch (cause) {
      setError(getError(cause))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="auth-layout">
      <section className="auth-story">
        <div className="auth-story-inner">
          <Brand />
          <div className="auth-pitch">
            <span className="eyebrow light">NGÂN HÀNG TRONG TẦM TAY</span>
            <h1>
              Quản lý tài chính
              <br />
              theo cách <em>đơn giản hơn.</em>
            </h1>
            <p>
              Theo dõi số dư, xem giao dịch và chuyển tiền trên một giao diện
              rõ ràng, dễ sử dụng.
            </p>
          </div>
          <div className="story-card">
            <span className="story-card-icon">
              <ShieldCheck size={22} />
            </span>
            <div>
              <strong>Bảo vệ tài khoản của bạn</strong>
              <span>
                Mọi thao tác đều được xác thực và kiểm tra quyền tại hệ thống
                ngân hàng.
              </span>
            </div>
          </div>
          <div className="orb orb-one" />
          <div className="orb orb-two" />
        </div>
      </section>
      <main className="auth-main">
        <div className="auth-box">
          <div className="mobile-brand">
            <Brand />
          </div>
          <div className="auth-heading">
            <span className="eyebrow">CHÀO MỪNG ĐẾN HUANBANK</span>
            <h2>{register ? 'Tạo tài khoản mới' : 'Đăng nhập tài khoản'}</h2>
            <p>
              {register
                ? 'Điền thông tin để bắt đầu sử dụng HuanBank.'
                : 'Nhập thông tin của bạn để tiếp tục.'}
            </p>
          </div>
          {notice && (
            <div className="alert success" role="status">
              <Check size={18} />
              {notice}
            </div>
          )}
          {error && (
            <div className="alert error" role="alert">
              {error}
            </div>
          )}
          {register ? (
            <form
              className="form-stack register-form"
              onSubmit={createAccount}
            >
              <div className="form-grid">
                <label>
                  Họ và tên
                  <input name="name" required placeholder="Nguyễn Văn A" />
                </label>
                <label>
                  Số điện thoại
                  <input
                    name="phone"
                    required
                    inputMode="tel"
                    placeholder="09..."
                  />
                </label>
              </div>
              <label>
                Email
                <input
                  name="email"
                  required
                  type="email"
                  placeholder="ban@example.com"
                />
              </label>
              <div className="form-grid">
                <label>
                  Ngày sinh
                  <input name="dateOfBirth" required type="date" />
                </label>
                <label>
                  Số tài khoản
                  <input
                    name="accountNumber"
                    required
                    placeholder="Nhập số tài khoản"
                  />
                </label>
              </div>
              <label>
                Địa chỉ <span className="optional">(không bắt buộc)</span>
                <input name="address" placeholder="Địa chỉ của bạn" />
              </label>
              <label>
                Mật khẩu
                <input
                  name="password"
                  required
                  type="password"
                  autoComplete="new-password"
                  placeholder="Tạo mật khẩu"
                />
              </label>
              <button className="button primary full" disabled={busy}>
                {busy ? 'Đang tạo tài khoản...' : 'Tạo tài khoản'}
                <ArrowRight size={18} />
              </button>
            </form>
          ) : (
            <form className="form-stack" onSubmit={login}>
              <label>
                Số tài khoản
                <input
                  required
                  autoComplete="username"
                  value={accountNumber}
                  onChange={(event) => setAccountNumber(event.target.value)}
                  placeholder="Nhập số tài khoản"
                />
              </label>
              <label>
                Mật khẩu
                <span className="password-field">
                  <input
                    required
                    autoComplete="current-password"
                    type={showPassword ? 'text' : 'password'}
                    value={password}
                    onChange={(event) => setPassword(event.target.value)}
                    placeholder="Nhập mật khẩu"
                  />
                  <button
                    type="button"
                    aria-label={
                      showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'
                    }
                    onClick={() => setShowPassword(!showPassword)}
                  >
                    {showPassword ? <EyeOff size={19} /> : <Eye size={19} />}
                  </button>
                </span>
              </label>
              <button className="button primary full" disabled={busy}>
                {busy ? 'Đang đăng nhập...' : 'Đăng nhập'}
                <ArrowRight size={18} />
              </button>
            </form>
          )}
          <p className="auth-switch">
            {register ? 'Đã có tài khoản?' : 'Chưa có tài khoản?'}{' '}
            <Link
              to={register ? routes.login : routes.register}
              state={{ from: state?.from }}
            >
              {register ? 'Đăng nhập' : 'Đăng ký ngay'}
            </Link>
          </p>
          <p className="auth-foot">
            <ShieldCheck size={16} /> Kết nối với HuanBank API của bạn
          </p>
        </div>
      </main>
    </div>
  )
}
