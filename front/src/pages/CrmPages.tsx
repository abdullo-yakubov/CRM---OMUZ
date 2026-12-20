import { Suspense, lazy, useMemo } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '../services/api'
import { StateView } from '../components/StateView'
import { LeadStatus, RiskLevel } from '../types/api'
import type { AtRiskStudent, Debtor, Lead, LeadStatusValue, PageResult, RiskTrendPoint } from '../types/api'

const FunnelChart = lazy(() => import('../components/FunnelChart'))
const RiskScene = lazy(() => import('../components/RiskScene'))
const RiskTrendChart = lazy(() => import('../components/RiskTrendChart'))
const colors = ['#6366f1', '#3b82f6', '#f59e0b', '#22c55e', '#ef4444']
const columns: { status: LeadStatusValue; key: string }[] = [
  { status: LeadStatus.New, key: 'leadNew' },
  { status: LeadStatus.Contacted, key: 'leadContacted' },
  { status: LeadStatus.TrialScheduled, key: 'leadTrial' },
  { status: LeadStatus.Won, key: 'leadWon' },
  { status: LeadStatus.Lost, key: 'leadLost' },
]

// Mirrors the server-side Lead state machine; the API remains authoritative.
const nextSteps: Record<number, LeadStatusValue[]> = {
  [LeadStatus.New]: [LeadStatus.Contacted, LeadStatus.Lost],
  [LeadStatus.Contacted]: [LeadStatus.TrialScheduled, LeadStatus.Lost],
  [LeadStatus.TrialScheduled]: [LeadStatus.Contacted, LeadStatus.Lost],
}
const statusKey = (s: number) => columns.find(c => c.status === s)?.key ?? 'status'

export function LeadsPage() {
  const { t } = useTranslation()
  const qc = useQueryClient()
  const q = useQuery({ queryKey: ['leads'], queryFn: () => api.get<PageResult<Lead>>('/api/v1/leads?pageSize=100') })
  const refresh = () => qc.invalidateQueries({ queryKey: ['leads'] })
  const move = useMutation({
    mutationFn: ({ id, status }: { id: string; status: LeadStatusValue }) => {
      const lostReason = status === LeadStatus.Lost ? window.prompt(t('lostReason')) : null
      if (status === LeadStatus.Lost && !lostReason?.trim()) return Promise.reject(new Error(t('lostReason')))
      return api.post(`/api/v1/leads/${id}/status`, { status, lostReason })
    },
    onSuccess: refresh,
  })
  const convert = useMutation({ mutationFn: (id: string) => api.post(`/api/v1/leads/${id}/convert`, {}), onSuccess: refresh })
  const error = (q.error ?? move.error ?? convert.error) as Error | null

  return <div className="content">
    <h1 className="title">{t('leads')}</h1>
    <StateView loading={q.isLoading} error={error} empty={!q.data?.items.length}>
      <section className="card" style={{ marginBottom: 14 }}><Suspense fallback={null}><FunnelChart data={columns.map((c, i) => ({ name: t(c.key), value: q.data?.items.filter(l => l.status === c.status).length ?? 0, color: colors[i] }))} /></Suspense></section>
      <div className="kanban" role="list">
        {columns.map(col => {
          const items = q.data?.items.filter(l => l.status === col.status) ?? []
          return <section key={col.status} className="kanban-col card" role="listitem" aria-label={t(col.key)}>
            <div className="card-title"><h2>{t(col.key)}</h2><span className="badge">{items.length}</span></div>
            {items.map(l => <article key={l.id} className="kanban-card">
              <strong>{l.fullName}</strong>
              <div className="muted" style={{ fontSize: 12 }}>{l.phone ?? l.email ?? '—'}{l.source ? ` · ${l.source}` : ''}</div>
              <div className="kanban-actions">
                {(nextSteps[l.status] ?? []).map(s => <button key={s} type="button" className="icon-button" disabled={move.isPending} onClick={() => move.mutate({ id: l.id, status: s })}>→ {t(statusKey(s))}</button>)}
                {(l.status === LeadStatus.Contacted || l.status === LeadStatus.TrialScheduled) && <button type="button" className="icon-button" disabled={convert.isPending} onClick={() => convert.mutate(l.id)}>{t('convert')}</button>}
              </div>
            </article>)}
          </section>
        })}
      </div>
    </StateView>
  </div>
}

const levelColor = { [RiskLevel.Low]: '#22c55e', [RiskLevel.Medium]: '#f59e0b', [RiskLevel.High]: '#ef4444' } as const

export function RiskPage() {
  const { t } = useTranslation()
  const risk = useQuery({ queryKey: ['at-risk'], queryFn: () => api.get<AtRiskStudent[]>('/api/v1/analytics/at-risk-students') })
  const bars = useMemo(() => (risk.data ?? []).slice(0, 36).map(s => ({ id: s.studentId, label: s.fullName, score: s.score, color: levelColor[s.level] })), [risk.data])
  const trend = useQuery({ queryKey: ['risk-trend'], queryFn: () => api.get<RiskTrendPoint[]>('/api/v1/analytics/risk-trend?days=30') })
  const debtors = useQuery({ queryKey: ['debtors'], queryFn: () => api.get<Debtor[]>('/api/v1/finance/debtors') })
  return <div className="content">
    <h1 className="title">{t('risk')}</h1>
    {bars.length > 0 && <section className="card" style={{ marginBottom: 14 }}><Suspense fallback={null}><RiskScene bars={bars} /></Suspense></section>}
    <section className="card" style={{ marginBottom: 14 }}>
      <div className="card-title"><h2>{t('riskTrend')}</h2></div>
      <StateView loading={trend.isLoading} error={trend.error} empty={!trend.data?.length}>
        <Suspense fallback={null}><RiskTrendChart data={trend.data ?? []} averageLabel={t('avgScore')} highRiskLabel={t('highRiskCount')} /></Suspense>
      </StateView>
    </section>
    <div className="layout-2">
      <section className="card">
        <div className="card-title"><h2>{t('atRisk')}</h2><span className="badge">{risk.data?.length ?? 0}</span></div>
        <StateView loading={risk.isLoading} error={risk.error} empty={!risk.data?.length}>
          {risk.data?.map(s => <div key={s.studentId} className="course-progress">
            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 8 }}><strong>{s.fullName}</strong><span style={{ color: levelColor[s.level] }}>{s.score}/100</span></div>
            <div className="progress"><span style={{ width: `${s.score}%`, background: levelColor[s.level] }} /></div>
            <div className="muted" style={{ fontSize: 12, marginTop: 6 }}>{s.factors.join(' · ')}</div>
          </div>)}
        </StateView>
      </section>
      <section className="card">
        <div className="card-title"><h2>{t('debtors')}</h2><span className="badge">{debtors.data?.length ?? 0}</span></div>
        <StateView loading={debtors.isLoading} error={debtors.error} empty={!debtors.data?.length}>
          <table><thead><tr><th>{t('student')}</th><th>{t('debt')}</th></tr></thead>
            <tbody>{debtors.data?.map(d => <tr key={d.studentId}><td>{d.fullName}</td><td>{d.debt.toLocaleString()} TJS</td></tr>)}</tbody></table>
        </StateView>
      </section>
    </div>
  </div>
}
