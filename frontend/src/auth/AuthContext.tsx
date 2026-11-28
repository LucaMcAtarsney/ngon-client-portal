import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { authApi } from '../api/endpoints'
import { getToken, setToken } from '../api/client'
import type { User } from '../types'

interface AuthContextValue {
  user: User | null
  loading: boolean
  isConsultant: boolean
  login: (email: string, password: string) => Promise<void>
  register: (input: { email: string; password: string; displayName: string; companyName?: string }) => Promise<void>
  updateUser: (user: User) => void
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  // Only "loading" when there is a stored token we still need to validate.
  const [loading, setLoading] = useState(() => !!getToken())

  // Restore a session from a stored token on first load.
  useEffect(() => {
    if (!getToken()) return
    authApi
      .me()
      .then(setUser)
      .catch(() => setToken(null))
      .finally(() => setLoading(false))
  }, [])

  const login = useCallback(async (email: string, password: string) => {
    const result = await authApi.login(email, password)
    setToken(result.token)
    setUser(result.user)
  }, [])

  const register = useCallback(
    async (input: { email: string; password: string; displayName: string; companyName?: string }) => {
      const result = await authApi.register(input)
      setToken(result.token)
      setUser(result.user)
    },
    [],
  )

  const updateUser = useCallback((updated: User) => setUser(updated), [])

  const logout = useCallback(() => {
    setToken(null)
    setUser(null)
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      loading,
      isConsultant: user?.roles.includes('Consultant') ?? false,
      login,
      register,
      updateUser,
      logout,
    }),
    [user, loading, login, register, updateUser, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used within an AuthProvider')
  return context
}
