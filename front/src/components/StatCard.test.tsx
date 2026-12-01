import { render,screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import { BookOpen } from 'lucide-react'
import { StatCard } from './StatCard'
test('renders metric',()=>{render(<StatCard icon={BookOpen} value={7} label="Курсы"/>);expect(screen.getByText('7')).toBeInTheDocument();expect(screen.getByText('Курсы')).toBeInTheDocument()})
