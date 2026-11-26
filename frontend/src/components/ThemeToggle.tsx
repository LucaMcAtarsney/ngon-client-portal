import { useState } from 'react'

function prefersLight(): boolean {
  return document.documentElement.classList.contains('light-mode')
}

export function ThemeToggle() {
  const [light, setLight] = useState(prefersLight)

  const toggle = () => {
    const next = !light
    setLight(next)
    document.documentElement.classList.toggle('light-mode', next)
    try {
      localStorage.setItem('theme', next ? 'light' : 'dark')
    } catch {
      /* ignore */
    }
  }

  return (
    <button type="button" className="btn-ghost" onClick={toggle} aria-label={`Switch to ${light ? 'dark' : 'light'} theme`}>
      [ {light ? 'light' : 'dark'} ]
    </button>
  )
}
