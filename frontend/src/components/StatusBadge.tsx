const statusColors: Record<string, string> = {
  // Project statuses
  Planning: 'badge-gray',
  Active: 'badge-blue',
  OnHold: 'badge-amber',
  Completed: 'badge-green',
  Cancelled: 'badge-red',
  // Ticket statuses
  Open: 'badge-blue',
  InProgress: 'badge-amber',
  Resolved: 'badge-green',
  Closed: 'badge-gray',
}

const priorityColors: Record<string, string> = {
  Low: 'badge-gray',
  Medium: 'badge-blue',
  High: 'badge-amber',
  Critical: 'badge-red',
}

function humanize(value: string): string {
  return value.replace(/([a-z])([A-Z])/g, '$1 $2')
}

export function StatusBadge({ value }: { value: string }) {
  return <span className={`badge ${statusColors[value] ?? 'badge-gray'}`}>{humanize(value)}</span>
}

export function PriorityBadge({ value }: { value: string }) {
  return <span className={`badge ${priorityColors[value] ?? 'badge-gray'}`}>{value}</span>
}
