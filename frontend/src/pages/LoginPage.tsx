import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { authApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { ThemeToggle } from '../components/ThemeToggle'
import './login.css'

type Mode = 'login' | 'register' | 'forgot' | 'reset'

const TITLES: Record<Mode, string> = {
  login: 'Sign in',
  register: 'Create your account',
  forgot: 'Reset your password',
  reset: 'Choose a new password',
}

const BLURBS: Record<Mode, string> = {
  login: 'Access your engagements, documents and support tickets.',
  register: 'Register as a client to get started.',
  forgot: "Enter your email and we'll send a reset link.",
  reset: 'Enter the reset token and your new password.',
}

export function LoginPage() {
  const { login, register } = useAuth()
  const navigate = useNavigate()

  const [mode, setMode] = useState<Mode>('login')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [companyName, setCompanyName] = useState('')
  const [resetToken, setResetToken] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [info, setInfo] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const switchMode = (next: Mode) => {
    setMode(next)
    setError(null)
    setInfo(null)
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setInfo(null)
    setSubmitting(true)
    try {
      if (mode === 'login') {
        await login(email, password)
        navigate('/')
      } else if (mode === 'register') {
        await register({ email, password, displayName, companyName: companyName || undefined })
        navigate('/')
      } else if (mode === 'forgot') {
        const result = await authApi.forgotPassword(email)
        if (result.resetToken) {
          // Dev mode: no email provider, so continue the flow in-app.
          setResetToken(result.resetToken)
          setMode('reset')
          setInfo('Dev mode: reset token loaded below. Set a new password.')
        } else {
          setInfo(result.message)
        }
      } else {
        await authApi.resetPassword({ email, token: resetToken, newPassword })
        setPassword('')
        setMode('login')
        setInfo('Password reset. You can now sign in.')
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Something went wrong. Please try again.')
    } finally {
      setSubmitting(false)
    }
  }

  const fillDemo = (demoEmail: string) => {
    switchMode('login')
    setEmail(demoEmail)
    setPassword('Passw0rd!')
  }

  const submitLabel = submitting
    ? 'Please wait…'
    : mode === 'login'
      ? 'Sign in'
      : mode === 'register'
        ? 'Create account'
        : mode === 'forgot'
          ? 'Send reset link'
          : 'Reset password'

  return (
    <div className="login-page">
      <div className="login-toggle">
        <ThemeToggle />
      </div>
      <div className="login-card">
        <div className="login-brand">
          <span className="brand-name">ngon</span>
          <span className="brand-path">/client-portal</span>
        </div>
        <h1>{TITLES[mode]}</h1>
        <p>{BLURBS[mode]}</p>

        <form onSubmit={handleSubmit}>
          {mode === 'register' && (
            <>
              <div className="field">
                <label htmlFor="displayName">Full name</label>
                <input id="displayName" value={displayName} onChange={(e) => setDisplayName(e.target.value)} required />
              </div>
              <div className="field">
                <label htmlFor="companyName">Company (optional)</label>
                <input id="companyName" value={companyName} onChange={(e) => setCompanyName(e.target.value)} />
              </div>
            </>
          )}

          {mode !== 'reset' && (
            <div className="field">
              <label htmlFor="email">Email</label>
              <input id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
            </div>
          )}

          {(mode === 'login' || mode === 'register') && (
            <div className="field">
              <label htmlFor="password">Password</label>
              <input id="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} required />
            </div>
          )}

          {mode === 'reset' && (
            <>
              <div className="field">
                <label htmlFor="resetToken">Reset token</label>
                <input id="resetToken" value={resetToken} onChange={(e) => setResetToken(e.target.value)} required />
              </div>
              <div className="field">
                <label htmlFor="newPassword">New password</label>
                <input id="newPassword" type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} minLength={8} required />
              </div>
            </>
          )}

          {error && <p className="error-text">{error}</p>}
          {info && <p className="muted" style={{ fontSize: '0.85rem' }}>{info}</p>}

          <button className="btn btn-primary" type="submit" disabled={submitting} style={{ width: '100%', justifyContent: 'center' }}>
            {submitLabel}
          </button>
        </form>

        <p className="login-switch">
          {mode === 'login' && (
            <>
              <button type="button" className="link-button" onClick={() => switchMode('forgot')}>
                Forgot password?
              </button>
              {' · '}
              <button type="button" className="link-button" onClick={() => switchMode('register')}>
                Register
              </button>
            </>
          )}
          {mode === 'register' && (
            <>
              Already registered?{' '}
              <button type="button" className="link-button" onClick={() => switchMode('login')}>
                Sign in
              </button>
            </>
          )}
          {(mode === 'forgot' || mode === 'reset') && (
            <button type="button" className="link-button" onClick={() => switchMode('login')}>
              Back to sign in
            </button>
          )}
        </p>

        {(mode === 'login' || mode === 'register') && (
          <div className="demo-box">
            <span className="muted">Demo accounts — password <code>Passw0rd!</code></span>
            <div className="row wrap-flex" style={{ marginTop: '0.6rem', gap: '0.5rem' }}>
              <button type="button" className="btn btn-sm" onClick={() => fillDemo('consultant@ngon.co.uk')}>
                [ consultant ]
              </button>
              <button type="button" className="btn btn-sm" onClick={() => fillDemo('client@acme.com')}>
                [ client ]
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
