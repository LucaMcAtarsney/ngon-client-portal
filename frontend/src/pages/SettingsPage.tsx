import { useState, type FormEvent } from 'react'
import { accountApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'

export function SettingsPage() {
  const { user, updateUser } = useAuth()

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Account settings</h1>
          <p className="muted">Manage your profile and password.</p>
        </div>
      </div>

      <div className="card" style={{ maxWidth: '34rem' }}>
        <h3 className="card-title">Profile</h3>
        <ProfileForm
          displayName={user?.displayName ?? ''}
          companyName={user?.companyName ?? ''}
          onSaved={updateUser}
        />
      </div>

      <div className="card" style={{ maxWidth: '34rem' }}>
        <h3 className="card-title">Password</h3>
        <ChangePasswordForm />
      </div>
    </div>
  )
}

function ProfileForm({
  displayName: initialName,
  companyName: initialCompany,
  onSaved,
}: {
  displayName: string
  companyName: string
  onSaved: (user: import('../types').User) => void
}) {
  const [displayName, setDisplayName] = useState(initialName)
  const [companyName, setCompanyName] = useState(initialCompany)
  const [status, setStatus] = useState<'idle' | 'saving' | 'saved'>('idle')
  const [error, setError] = useState<string | null>(null)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setStatus('saving')
    try {
      const updated = await accountApi.updateProfile({ displayName, companyName: companyName || undefined })
      onSaved(updated)
      setStatus('saved')
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not save your profile.')
      setStatus('idle')
    }
  }

  return (
    <form onSubmit={submit}>
      <div className="field">
        <label htmlFor="displayName">Full name</label>
        <input id="displayName" value={displayName} onChange={(e) => { setDisplayName(e.target.value); setStatus('idle') }} required />
      </div>
      <div className="field">
        <label htmlFor="companyName">Company</label>
        <input id="companyName" value={companyName} onChange={(e) => { setCompanyName(e.target.value); setStatus('idle') }} />
      </div>
      {error && <p className="error-text">{error}</p>}
      <div className="row" style={{ gap: '1rem' }}>
        <button type="submit" className="btn btn-primary" disabled={status === 'saving'}>
          {status === 'saving' ? 'Saving…' : 'Save profile'}
        </button>
        {status === 'saved' && <span className="muted">Saved.</span>}
      </div>
    </form>
  )
}

function ChangePasswordForm() {
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [status, setStatus] = useState<'idle' | 'saving' | 'saved'>('idle')
  const [error, setError] = useState<string | null>(null)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setStatus('saving')
    try {
      await accountApi.changePassword({ currentPassword, newPassword })
      setCurrentPassword('')
      setNewPassword('')
      setStatus('saved')
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not change your password.')
      setStatus('idle')
    }
  }

  return (
    <form onSubmit={submit}>
      <div className="field">
        <label htmlFor="currentPassword">Current password</label>
        <input id="currentPassword" type="password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} required />
      </div>
      <div className="field">
        <label htmlFor="newPassword">New password</label>
        <input id="newPassword" type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} minLength={8} required />
      </div>
      {error && <p className="error-text">{error}</p>}
      <div className="row" style={{ gap: '1rem' }}>
        <button type="submit" className="btn btn-primary" disabled={status === 'saving'}>
          {status === 'saving' ? 'Updating…' : 'Change password'}
        </button>
        {status === 'saved' && <span className="muted">Password changed.</span>}
      </div>
    </form>
  )
}
