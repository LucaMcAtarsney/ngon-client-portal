export type Role = 'Client' | 'Consultant'

export interface Paged<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface ListParams {
  page?: number
  pageSize?: number
  search?: string
  status?: string
}

export interface User {
  id: string
  email: string
  displayName: string
  companyName: string | null
  roles: Role[]
}

export interface AuthResponse {
  token: string
  expiresAt: string
  user: User
}

export interface Project {
  id: string
  name: string
  description: string
  status: string
  clientUserId: string
  clientName: string
  startDate: string
  targetEndDate: string | null
  createdAt: string
  documentCount: number
  openTicketCount: number
}

export interface ClientSummary {
  id: string
  displayName: string
  companyName: string | null
  email: string
}

export interface ClientListItem {
  id: string
  displayName: string
  companyName: string | null
  email: string
  projectCount: number
}

export interface ClientDetail {
  client: ClientListItem
  projects: Project[]
}

export interface OrganizationListItem {
  id: string
  name: string
  contactCount: number
  projectCount: number
}

export interface OrganizationDetail {
  organization: OrganizationListItem
  contacts: ClientListItem[]
  projects: Project[]
}

export interface Ticket {
  id: string
  projectId: string
  projectName: string
  title: string
  description: string
  status: string
  priority: string
  createdByUserId: string
  createdByName: string
  createdAt: string
  updatedAt: string
  commentCount: number
}

export interface Comment {
  id: string
  authorUserId: string
  authorName: string
  body: string
  createdAt: string
}

export interface TicketDetail {
  ticket: Ticket
  comments: Comment[]
}

export interface DocumentItem {
  id: string
  projectId: string
  fileName: string
  contentType: string
  sizeBytes: number
  uploadedByUserId: string
  uploadedByName: string
  createdAt: string
}

export interface InvoiceLine {
  id: string
  description: string
  quantity: number
  unitPrice: number
  lineTotal: number
}

export interface Invoice {
  id: string
  number: string
  projectId: string
  projectName: string
  clientUserId: string
  clientName: string
  status: string
  isOverdue: boolean
  issueDate: string
  dueDate: string
  total: number
  lineCount: number
  createdAt: string
}

export interface InvoiceDetail {
  invoice: Invoice
  notes: string
  lines: InvoiceLine[]
}

export interface ActivityItem {
  id: string
  actorName: string
  action: string
  entityType: string
  summary: string
  linkPath: string | null
  createdAt: string
}

export interface NotificationItem {
  id: string
  message: string
  linkPath: string | null
  isRead: boolean
  createdAt: string
}

export interface ProjectStatusCount {
  status: string
  count: number
}

export interface AiStatus {
  available: boolean
  model: string
}

export interface PrioritySuggestion {
  priority: string
  reason: string
}

export interface DashboardSummary {
  totalProjects: number
  activeProjects: number
  openTickets: number
  totalDocuments: number
  projectsByStatus: ProjectStatusCount[]
  recentTickets: {
    id: string
    title: string
    status: string
    priority: string
    projectName: string
    updatedAt: string
  }[]
}
