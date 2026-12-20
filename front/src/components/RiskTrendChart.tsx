import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'

export type RiskTrendSeries = { day: string; averageScore: number; highRisk: number }

export function formatDay(day: string): string {
  const [, month, date] = day.split('-')
  return `${date}.${month}`
}

export default function RiskTrendChart({ data, averageLabel, highRiskLabel }: { data: RiskTrendSeries[]; averageLabel: string; highRiskLabel: string }) {
  const rows = data.map(d => ({ ...d, label: formatDay(d.day) }))
  return <div style={{ width: '100%', height: 220 }} role="img" aria-label={`${averageLabel}: ${rows.map(r => `${r.label} ${r.averageScore}`).join(', ')}`}>
    <ResponsiveContainer>
      <LineChart data={rows} margin={{ top: 8, right: 8, bottom: 0, left: -20 }}>
        <CartesianGrid strokeDasharray="3 3" stroke="var(--border)" vertical={false} />
        <XAxis dataKey="label" stroke="var(--muted)" fontSize={12} />
        <YAxis yAxisId="score" domain={[0, 100]} stroke="var(--muted)" fontSize={12} />
        <YAxis yAxisId="count" orientation="right" allowDecimals={false} stroke="var(--muted)" fontSize={12} />
        <Tooltip contentStyle={{ background: 'var(--surface)', border: '1px solid var(--border)', borderRadius: 10 }} />
        <Line yAxisId="score" type="monotone" dataKey="averageScore" name={averageLabel} stroke="#f59e0b" strokeWidth={2} dot={false} />
        <Line yAxisId="count" type="monotone" dataKey="highRisk" name={highRiskLabel} stroke="#ef4444" strokeWidth={2} dot={false} />
      </LineChart>
    </ResponsiveContainer>
  </div>
}
