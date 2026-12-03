// Monochrome chips — all outlined for a consistent look; emphasis encodes
// meaning through contrast: strong (bold, full-contrast) = needs attention,
// neutral = in flight, dim (faint) = settled.
const strongStatuses = new Set(['Active', 'Open', 'Critical', 'High', 'Overdue'])
const dimStatuses = new Set([
  'Completed', 'Closed', 'Resolved', 'Cancelled', 'Low', 'OnHold', 'Planning', 'Paid', 'Draft',
])

function humanize(value: string): string {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .toLowerCase()
}

function chipClass(value: string): string {
  if (strongStatuses.has(value)) return 'chip chip-strong'
  if (dimStatuses.has(value)) return 'chip chip-dim'
  return 'chip'
}

export function StatusBadge({ value }: { value: string }) {
  return <span className={chipClass(value)}>{humanize(value)}</span>
}

export function PriorityBadge({ value }: { value: string }) {
  return <span className={chipClass(value)}>{humanize(value)}</span>
}
