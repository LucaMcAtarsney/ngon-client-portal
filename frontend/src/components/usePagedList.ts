import { useEffect, useRef, useState } from 'react'
import type { ListParams, Paged } from '../types'

const PAGE_SIZE = 10

/**
 * Manages search (debounced), status filter and paging for a list endpoint.
 * The fetcher is held in a ref so callers don't need to memoise it.
 */
export function usePagedList<T>(fetcher: (params: ListParams) => Promise<Paged<T>>) {
  const fetcherRef = useRef(fetcher)
  useEffect(() => {
    fetcherRef.current = fetcher
  })

  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [debounced, setDebounced] = useState('')
  const [data, setData] = useState<Paged<T> | null>(null)
  const [error, setError] = useState<string | null>(null)

  // Debounce the search box; a new query resets to the first page.
  useEffect(() => {
    const id = setTimeout(() => {
      setDebounced(search)
      setPage(1)
    }, 300)
    return () => clearTimeout(id)
  }, [search])

  const changeSearch = (value: string) => setSearch(value)
  const changeStatus = (value: string) => {
    setStatus(value)
    setPage(1)
  }

  useEffect(() => {
    let active = true
    fetcherRef.current({ page, pageSize: PAGE_SIZE, search: debounced, status: status || undefined })
      .then((r) => active && setData(r))
      .catch(() => active && setError('Could not load this list.'))
    return () => {
      active = false
    }
  }, [page, debounced, status])

  return { search, changeSearch, status, changeStatus, page, setPage, data, error }
}
