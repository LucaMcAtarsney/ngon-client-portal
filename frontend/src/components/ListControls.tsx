import './list-controls.css'

interface ToolbarProps {
  search: string
  onSearch: (value: string) => void
  placeholder?: string
  status?: string
  statusOptions?: string[]
  onStatus?: (value: string) => void
  children?: React.ReactNode
}

/** Search box + optional status filter, sitting above a list. */
export function ListToolbar({ search, onSearch, placeholder, status, statusOptions, onStatus, children }: ToolbarProps) {
  return (
    <div className="list-toolbar">
      <input
        className="list-search"
        value={search}
        onChange={(e) => onSearch(e.target.value)}
        placeholder={placeholder ?? 'Search…'}
        aria-label="Search"
      />
      {statusOptions && onStatus && (
        <select className="list-filter" value={status ?? ''} onChange={(e) => onStatus(e.target.value)} aria-label="Filter by status">
          <option value="">All statuses</option>
          {statusOptions.map((s) => (
            <option key={s} value={s}>
              {s.replace(/([a-z])([A-Z])/g, '$1 $2')}
            </option>
          ))}
        </select>
      )}
      <div className="list-toolbar-spacer" />
      {children}
    </div>
  )
}

interface PagerProps {
  page: number
  totalPages: number
  totalCount: number
  onPage: (page: number) => void
}

export function Pager({ page, totalPages, totalCount, onPage }: PagerProps) {
  if (totalCount === 0) return null
  return (
    <div className="pager">
      <span className="muted">
        {totalCount} result{totalCount === 1 ? '' : 's'} · page {page} of {Math.max(1, totalPages)}
      </span>
      <div className="row" style={{ gap: '0.5rem' }}>
        <button className="btn btn-sm" disabled={page <= 1} onClick={() => onPage(page - 1)}>
          ← prev
        </button>
        <button className="btn btn-sm" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>
          next →
        </button>
      </div>
    </div>
  )
}
