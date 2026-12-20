import { expect, test } from 'vitest'
import { filterItems } from './CommandPalette'
test('filters case-insensitively and returns all for blank query', () => {
  const items = [{ label: 'Лиды' }, { label: 'Расписание' }]
  expect(filterItems(items, 'ЛИД')).toEqual([{ label: 'Лиды' }])
  expect(filterItems(items, '  ')).toHaveLength(2)
})
