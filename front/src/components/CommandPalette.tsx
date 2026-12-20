import { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

export type PaletteItem = { key: string; to: string }

export function filterItems<T extends { label: string }>(items: T[], query: string): T[] {
  const q = query.trim().toLowerCase()
  return q ? items.filter(i => i.label.toLowerCase().includes(q)) : items
}

export function CommandPalette({ items }: { items: PaletteItem[] }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [query, setQuery] = useState('')
  const [index, setIndex] = useState(0)
  const input = useRef<HTMLInputElement>(null)
  const labelled = useMemo(() => items.map(i => ({ ...i, label: t(i.key) })), [items, t])
  const results = filterItems(labelled, query)

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); setOpen(o => !o) }
      else if (e.key === 'Escape') setOpen(false)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])
  useEffect(() => { if (open) { setQuery(''); setIndex(0); input.current?.focus() } }, [open])

  if (!open) return null
  const go = (to: string) => { setOpen(false); navigate(to) }
  const onInputKey = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowDown') { e.preventDefault(); setIndex(i => Math.min(i + 1, results.length - 1)) }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setIndex(i => Math.max(i - 1, 0)) }
    else if (e.key === 'Enter' && results[index]) go(results[index].to)
  }
  return <div className="palette-backdrop" onMouseDown={() => setOpen(false)}>
    <div className="palette card" role="dialog" aria-modal="true" aria-label={t('commandPalette')} onMouseDown={e => e.stopPropagation()}>
      <input ref={input} className="palette-input" value={query} placeholder={t('commandPalette')} onChange={e => { setQuery(e.target.value); setIndex(0) }} onKeyDown={onInputKey} role="combobox" aria-expanded="true" aria-controls="palette-list" />
      <ul id="palette-list" role="listbox">
        {results.map((r, i) => <li key={r.to} role="option" aria-selected={i === index} className={i === index ? 'active' : ''} onMouseEnter={() => setIndex(i)} onClick={() => go(r.to)}>{r.label}</li>)}
        {!results.length && <li className="muted">{t('empty')}</li>}
      </ul>
    </div>
  </div>
}
