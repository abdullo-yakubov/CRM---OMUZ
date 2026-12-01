import { AlertTriangle, Inbox, LoaderCircle } from 'lucide-react'
import { useTranslation } from 'react-i18next'
export function StateView({ loading, error, empty, children }: { loading?: boolean; error?: Error|null; empty?: boolean; children: React.ReactNode }) {
  const {t}=useTranslation()
  if (loading) return <div className="state"><div><LoaderCircle className="animate-spin"/><p>{t('loading')}</p></div></div>
  if (error) return <div className="state"><div className="error"><AlertTriangle/><p>{error.message}</p></div></div>
  if (empty) return <div className="state"><div><Inbox/><p>{t('empty')}</p></div></div>
  return <>{children}</>
}
