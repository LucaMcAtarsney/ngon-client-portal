import type {
  ActivityItem,
  AiStatus,
  AuthResponse,
  NotificationItem,
  ClientDetail,
  ClientListItem,
  ClientSummary,
  Comment,
  DashboardSummary,
  DocumentItem,
  Invoice,
  InvoiceDetail,
  ListParams,
  OrganizationDetail,
  OrganizationListItem,
  Paged,
  PrioritySuggestion,
  Project,
  Ticket,
  TicketDetail,
  User,
} from '../types'
import { api } from './client'

/** Builds a `?page=…&search=…` query string from list params (omitting blanks). */
function listQuery(params: ListParams = {}): string {
  const q = new URLSearchParams()
  if (params.page) q.set('page', String(params.page))
  if (params.pageSize) q.set('pageSize', String(params.pageSize))
  if (params.search?.trim()) q.set('search', params.search.trim())
  if (params.status) q.set('status', params.status)
  const s = q.toString()
  return s ? `?${s}` : ''
}

/** For dropdowns / the command palette: fetch a large single page and return the items. */
const ALL: ListParams = { pageSize: 200 }

export const authApi = {
  login: (email: string, password: string) =>
    api.post<AuthResponse>('/api/auth/login', { email, password }),
  register: (input: { email: string; password: string; displayName: string; companyName?: string }) =>
    api.post<AuthResponse>('/api/auth/register', input),
  me: () => api.get<User>('/api/auth/me'),
  forgotPassword: (email: string) =>
    api.post<{ message: string; resetToken?: string }>('/api/auth/forgot-password', { email }),
  resetPassword: (input: { email: string; token: string; newPassword: string }) =>
    api.post<void>('/api/auth/reset-password', input),
}

export const accountApi = {
  updateProfile: (input: { displayName: string; companyName?: string }) =>
    api.put<User>('/api/account/profile', input),
  changePassword: (input: { currentPassword: string; newPassword: string }) =>
    api.post<void>('/api/account/change-password', input),
}

export const projectsApi = {
  page: (params?: ListParams) => api.get<Paged<Project>>(`/api/projects${listQuery(params)}`),
  list: () => api.get<Paged<Project>>(`/api/projects${listQuery(ALL)}`).then((r) => r.items),
  get: (id: string) => api.get<Project>(`/api/projects/${id}`),
  create: (input: {
    name: string
    description: string
    clientUserId: string
    startDate: string
    targetEndDate?: string | null
  }) => api.post<Project>('/api/projects', input),
  update: (id: string, input: { name: string; description: string; status: string; targetEndDate?: string | null }) =>
    api.put<Project>(`/api/projects/${id}`, input),
  clients: () => api.get<ClientSummary[]>('/api/users/clients'),
}

export const clientsApi = {
  page: (params?: ListParams) => api.get<Paged<ClientListItem>>(`/api/clients${listQuery(params)}`),
  list: () => api.get<Paged<ClientListItem>>(`/api/clients${listQuery(ALL)}`).then((r) => r.items),
  get: (id: string) => api.get<ClientDetail>(`/api/clients/${id}`),
  create: (input: { email: string; displayName: string; companyName?: string; organizationId?: string; password: string }) =>
    api.post<ClientListItem>('/api/clients', input),
}

export const organizationsApi = {
  page: (params?: ListParams) => api.get<Paged<OrganizationListItem>>(`/api/organizations${listQuery(params)}`),
  list: () => api.get<Paged<OrganizationListItem>>(`/api/organizations${listQuery(ALL)}`).then((r) => r.items),
  get: (id: string) => api.get<OrganizationDetail>(`/api/organizations/${id}`),
  create: (input: { name: string }) => api.post<OrganizationListItem>('/api/organizations', input),
}

export const ticketsApi = {
  page: (params?: ListParams, projectId?: string) =>
    api.get<Paged<Ticket>>(`/api/tickets${listQuery(params)}${projectId ? `${listQuery(params) ? '&' : '?'}projectId=${projectId}` : ''}`),
  list: () => api.get<Paged<Ticket>>(`/api/tickets${listQuery(ALL)}`).then((r) => r.items),
  get: (id: string) => api.get<TicketDetail>(`/api/tickets/${id}`),
  create: (input: { projectId: string; title: string; description: string; priority: string }) =>
    api.post<Ticket>('/api/tickets', input),
  updateStatus: (id: string, status: string) =>
    api.put<Ticket>(`/api/tickets/${id}/status`, { status }),
  addComment: (id: string, body: string) =>
    api.post<Comment>(`/api/tickets/${id}/comments`, { body }),
}

export const documentsApi = {
  list: (projectId: string) => api.get<DocumentItem[]>(`/api/documents?projectId=${projectId}`),
  upload: (projectId: string, file: File) => {
    const form = new FormData()
    form.append('projectId', projectId)
    form.append('file', file)
    return api.postForm<DocumentItem>('/api/documents', form)
  },
  download: async (id: string, fileName: string) => {
    const blob = await api.getBlob(`/api/documents/${id}/download`)
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
  },
}

export const invoicesApi = {
  page: (params?: ListParams) => api.get<Paged<Invoice>>(`/api/invoices${listQuery(params)}`),
  list: () => api.get<Paged<Invoice>>(`/api/invoices${listQuery(ALL)}`).then((r) => r.items),
  get: (id: string) => api.get<InvoiceDetail>(`/api/invoices/${id}`),
  create: (input: {
    projectId: string
    dueDate: string
    notes?: string
    lines: { description: string; quantity: number; unitPrice: number }[]
  }) => api.post<Invoice>('/api/invoices', input),
  updateStatus: (id: string, status: string) =>
    api.put<Invoice>(`/api/invoices/${id}/status`, { status }),
}

export const dashboardApi = {
  summary: () => api.get<DashboardSummary>('/api/dashboard/summary'),
}

export const activityApi = {
  recent: (limit = 50) => api.get<ActivityItem[]>(`/api/activity?limit=${limit}`),
}

export const notificationsApi = {
  recent: (limit = 30) => api.get<NotificationItem[]>(`/api/notifications?limit=${limit}`),
  unreadCount: () => api.get<{ count: number }>('/api/notifications/unread-count'),
  markRead: (id: string) => api.post<void>(`/api/notifications/${id}/read`),
  markAllRead: () => api.post<void>('/api/notifications/read-all'),
}

export const aiApi = {
  status: () => api.get<AiStatus>('/api/ai/status'),
  ticketSummary: (id: string, onChunk: (t: string) => void, signal?: AbortSignal) =>
    api.stream(`/api/ai/tickets/${id}/summary`, onChunk, signal),
  draftReply: (id: string, onChunk: (t: string) => void, signal?: AbortSignal) =>
    api.stream(`/api/ai/tickets/${id}/draft-reply`, onChunk, signal),
  projectDigest: (id: string, onChunk: (t: string) => void, signal?: AbortSignal) =>
    api.stream(`/api/ai/projects/${id}/digest`, onChunk, signal),
  suggestPriority: (title: string, description: string) =>
    api.post<PrioritySuggestion>('/api/ai/suggest-priority', { title, description }),
  chat: (
    messages: { role: 'user' | 'assistant'; content: string }[],
    onChunk: (t: string) => void,
    signal?: AbortSignal,
  ) => api.streamPost('/api/ai/chat', { messages }, onChunk, signal),
}
