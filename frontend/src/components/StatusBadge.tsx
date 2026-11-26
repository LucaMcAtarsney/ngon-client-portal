// Monochrome chips. Emphasis encodes meaning where colour can't:
// solid (inverted) = needs attention, outline = in flight, dim = settled.
const solidStatuses = new Set(['Active', 'Open', 'Critical', 'High', 'Overdue'])
const dimStatuses = new Set([
  'Completed', 'Closed', 'Resolved', 'Cancelled', 'Low', 'OnHold', 'Planning', 'Paid', 'Draft',
])

function humanize(value: string): string {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .toLowerCase()
}

function chipClass(value: string): string {
  if (solidStatuses.has(value)) return 'chip chip-solid'
  if (dimStatuses.has(value)) return 'chip chip-dim'
  return 'chip'
}

export function StatusBadge({ value }: { value: string }) {
  return <span className={chipClass(value)}>{humanize(value)}</span>
}

export function PriorityBadge({ value }: { value: string }) {
  return <span className={chipClass(value)}>{humanize(value)}</span>
}
