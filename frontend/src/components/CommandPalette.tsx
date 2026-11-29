import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { clientsApi, invoicesApi, organizationsApi, projectsApi, ticketsApi } from '../api/endpoints'
import { fuzzyScore } from './fuzzy'
import './command-palette.css'

interface Command {
  id: string
  label: string
  group: string
  hint?: string
  run: () => void
}

function toggleTheme() {
  const next = !document.documentElement.classList.contains('light-mode')
  document.documentElement.classList.toggle('light-mode', next)
  try {
    localStorage.setItem('theme', next ? 'light' : 'dark')
  } catch {
    /* ignore */
  }
}

export function CommandPalette() {
  const navigate = useNavigate()
  const { isConsultant, logout } = useAuth()
  const [open, setOpen] = useState(false)
  const [query, setQuery] = useState('')
  const [active, setActive] = useState(0)
  const [dataCommands, setDataCommands] = useState<Command[]>([])
  const inputRef = useRef<HTMLInputElement>(null)
  const listRef = useRef<HTMLUListElement>(null)

  const close = useCallback(() => {
    setOpen(false)
    setQuery('')
    setActive(0)
  }, [])

  // Global ⌘K / Ctrl+K toggle, plus a custom event from the sidebar button.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setOpen((v) => !v)
      }
    }
    const onOpen = () => setOpen(true)
    window.addEventListener('keydown', onKey)
    window.addEventListener('open-command-palette', onOpen)
    return () => {
      window.removeEventListener('keydown', onKey)
      window.removeEventListener('open-command-palette', onOpen)
    }
  }, [])

  useEffect(() => {
    if (open) setTimeout(() => inputRef.current?.focus(), 0)
  }, [open])

  // Load searchable records the first time the palette opens.
  useEffect(() => {
    if (!open || dataCommands.length > 0) return
    const go = (path: string) => () => {
      navigate(path)
      close()
    }
    Promise.allSettled([
      projectsApi.list(),
      ticketsApi.list(),
      invoicesApi.list(),
      isConsultant ? clientsApi.list() : Promise.resolve([]),
      isConsultant ? organizationsApi.list() : Promise.resolve([]),
    ]).then(([projects, tickets, invoices, clients, orgs]) => {
      const cmds: Command[] = []
      if (projects.status === 'fulfilled')
        for (const p of projects.value)
          cmds.push({ id: `p-${p.id}`, label: p.name, group: 'Projects', hint: p.clientName, run: go(`/projects/${p.id}`) })
      if (tickets.status === 'fulfilled')
        for (const t of tickets.value)
          cmds.push({ id: `t-${t.id}`, label: t.title, group: 'Tickets', hint: t.projectName, run: go(`/tickets/${t.id}`) })
      if (invoices.status === 'fulfilled')
        for (const inv of invoices.value)
          cmds.push({ id: `i-${inv.id}`, label: `${inv.number} — ${inv.projectName}`, group: 'Invoices', run: go(`/invoices/${inv.id}`) })
      if (clients.status === 'fulfilled')
        for (const c of clients.value)
          cmds.push({ id: `c-${c.id}`, label: c.displayName, group: 'Clients', hint: c.companyName ?? undefined, run: go(`/clients/${c.id}`) })
      if (orgs.status === 'fulfilled')
        for (const o of orgs.value)
          cmds.push({ id: `o-${o.id}`, label: o.name, group: 'Orgs', run: go(`/organizations/${o.id}`) })
      setDataCommands(cmds)
    })
  }, [open, dataCommands.length, isConsultant, navigate, close])

  const commands = useMemo<Command[]>(() => {
    const go = (path: string) => () => {
      navigate(path)
      close()
    }
    const nav: Command[] = [
      { id: 'nav-dash', label: 'Dashboard', group: 'Go to', run: go('/') },
      { id: 'nav-proj', label: 'Projects', group: 'Go to', run: go('/projects') },
      { id: 'nav-tick', label: 'Tickets', group: 'Go to', run: go('/tickets') },
      { id: 'nav-inv', label: 'Invoices', group: 'Go to', run: go('/invoices') },
      { id: 'nav-act', label: 'Activity', group: 'Go to', run: go('/activity') },
    ]
    if (isConsultant) {
      nav.push({ id: 'nav-cli', label: 'Clients', group: 'Go to', run: go('/clients') })
      nav.push({ id: 'nav-org', label: 'Organisations', group: 'Go to', run: go('/organizations') })
    }

    const actions: Command[] = [
      { id: 'act-theme', label: 'Toggle light / dark theme', group: 'Actions', run: () => { toggleTheme(); close() } },
      { id: 'act-logout', label: 'Sign out', group: 'Actions', run: () => { logout(); navigate('/login'); close() } },
    ]
    if (isConsultant) {
      actions.unshift(
        { id: 'act-new-proj', label: 'New project', group: 'Actions', run: go('/projects') },
        { id: 'act-new-inv', label: 'New invoice', group: 'Actions', run: go('/invoices') },
        { id: 'act-new-cli', label: 'New client', group: 'Actions', run: go('/clients') },
      )
    }
    actions.unshift({ id: 'act-new-ticket', label: 'Raise ticket', group: 'Actions', run: go('/tickets') })

    return [...nav, ...actions, ...dataCommands]
  }, [navigate, close, logout, isConsultant, dataCommands])

  const results = useMemo(() => {
    if (!query.trim()) return commands.slice(0, 8)
    return commands
      .map((c) => ({ c, s: fuzzyScore(query.trim(), `${c.label} ${c.hint ?? ''}`) }))
      .filter((r): r is { c: Command; s: number } => r.s !== null)
      .sort((a, b) => b.s - a.s)
      .slice(0, 12)
      .map((r) => r.c)
  }, [query, commands])

  useEffect(() => {
    listRef.current?.querySelector('.cmd-item.active')?.scrollIntoView({ block: 'nearest' })
  }, [active])

  if (!open) return null

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') close()
    else if (e.key === 'ArrowDown') { e.preventDefault(); setActive((a) => Math.min(a + 1, results.length - 1)) }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => Math.max(a - 1, 0)) }
    else if (e.key === 'Enter') { e.preventDefault(); results[active]?.run() }
  }

  return (
    <div className="cmd-backdrop" onClick={close}>
      <div className="cmd-panel" onClick={(e) => e.stopPropagation()} onKeyDown={onKeyDown}>
        <input
          ref={inputRef}
          className="cmd-input"
          value={query}
          onChange={(e) => {
            setQuery(e.target.value)
            setActive(0)
          }}
          placeholder="Search or jump to…"
          aria-label="Command palette"
        />
        {results.length === 0 ? (
          <div className="cmd-empty muted">No matches</div>
        ) : (
          <ul className="cmd-list" ref={listRef}>
            {results.map((c, i) => (
              <li
                key={c.id}
                className={`cmd-item ${i === active ? 'active' : ''}`}
                onMouseEnter={() => setActive(i)}
                onClick={() => c.run()}
              >
                <span className="cmd-group">{c.group}</span>
                <span className="cmd-label">{c.label}</span>
                {c.hint && <span className="cmd-hint muted">{c.hint}</span>}
              </li>
            ))}
          </ul>
        )}
        <div className="cmd-foot muted">
          <span>↑↓ navigate</span>
          <span>↵ open</span>
          <span>esc close</span>
        </div>
      </div>
    </div>
  )
}
