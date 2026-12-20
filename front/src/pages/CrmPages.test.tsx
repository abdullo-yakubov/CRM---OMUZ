import { render, screen } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { expect, test, vi } from 'vitest'
import '../app/i18n'
import '../app/i18n-crm'
import { LeadsPage } from './CrmPages'

vi.mock('../services/api', () => ({
  api: { get: vi.fn().mockResolvedValue({ items: [{ id: '1', fullName: 'Ali Valiev', status: 1, branchId: 'b', version: 1 }], page: 1, pageSize: 100, totalCount: 1, totalPages: 1 }), post: vi.fn() },
}))

test('places a contacted lead in its column with allowed transitions', async () => {
  render(<QueryClientProvider client={new QueryClient()}><LeadsPage /></QueryClientProvider>)
  expect(await screen.findByText('Ali Valiev')).toBeInTheDocument()
  expect(screen.getByText('Конвертировать в студента')).toBeInTheDocument()
})
