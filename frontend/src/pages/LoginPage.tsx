import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { ApiError } from '../api/client'
import { ThemeToggle } from '../components/ThemeToggle'
import './login.css'

export function LoginPage() {
  const { login, register } = useAuth()
  const navigate = useNavigate()

  const [mode, setMode] = useState<'login' | 'register'>('login')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [companyName, setCompanyName] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      if (mode === 'login') {
        await login(email, password)
      } else {
        await register({ email, password, displayName, companyName: companyName || undefined })
      }
      navigate('/')
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Something went wrong. Please try again.')
    } finally {
      setSubmitting(false)
    }
  }

  const fillDemo = (demoEmail: string) => {
    setMode('login')
    setEmail(demoEmail)
    setPassword('Passw0rd!')
  }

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
        <h1>{mode === 'login' ? 'Sign in' : 'Create your account'}</h1>
        <p>
          {mode === 'login'
            ? 'Access your engagements, documents and support tickets.'
            : 'Register as a client to get started.'}
        </p>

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
          <div className="field">
            <label htmlFor="email">Email</label>
            <input id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
          </div>
          <div className="field">
            <label htmlFor="password">Password</label>
            <input
              id="password"
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
            />
          </div>

          {error && <p className="error-text">{error}</p>}

          <button className="btn btn-primary" type="submit" disabled={submitting} style={{ width: '100%', justifyContent: 'center' }}>
            {submitting ? 'Please wait…' : mode === 'login' ? 'Sign in' : 'Create account'}
          </button>
        </form>

        <p className="login-switch">
          {mode === 'login' ? "Don't have an account? " : 'Already registered? '}
          <button
            type="button"
            className="link-button"
            onClick={() => {
              setMode(mode === 'login' ? 'register' : 'login')
              setError(null)
            }}
          >
            {mode === 'login' ? 'Register' : 'Sign in'}
          </button>
        </p>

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
      </div>
    </div>
  )
}
