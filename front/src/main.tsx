import { createRoot } from 'react-dom/client'
import { Provider } from 'react-redux'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { App } from './app/App'
import { store } from './store'
import './app/i18n'
import './styles/index.css'

const queryClient=new QueryClient({defaultOptions:{queries:{staleTime:30_000,retry:1}}})
createRoot(document.getElementById('root')!).render(<Provider store={store}><QueryClientProvider client={queryClient}><App/></QueryClientProvider></Provider>)
