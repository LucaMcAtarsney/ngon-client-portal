/**
 * Lightweight subsequence fuzzy match. Returns a score (higher = better) or
 * null when the query characters don't all appear in order. Consecutive and
 * word-start matches score higher, so "ninv" ranks "New invoice" well.
 */
export function fuzzyScore(query: string, text: string): number | null {
  if (!query) return 0
  const q = query.toLowerCase()
  const t = text.toLowerCase()

  let score = 0
  let ti = 0
  let prevMatch = -2
  for (let qi = 0; qi < q.length; qi++) {
    const ch = q[qi]
    const found = t.indexOf(ch, ti)
    if (found === -1) return null

    score += 1
    if (found === prevMatch + 1) score += 2 // consecutive
    if (found === 0 || /\s|[-/]/.test(t[found - 1])) score += 3 // word start
    prevMatch = found
    ti = found + 1
  }
  // Prefer shorter targets when scores tie.
  return score - text.length * 0.01
}
