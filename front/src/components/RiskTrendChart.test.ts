import { describe, expect, it } from 'vitest'
import { formatDay } from './RiskTrendChart'

describe('formatDay', () => {
  it('formats ISO date as dd.MM', () => {
    expect(formatDay('2026-12-05')).toBe('05.12')
  })
})
