import { Bar, BarChart, CartesianGrid, Cell, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'

export type FunnelPoint = { name: string; value: number; color: string }

export default function FunnelChart({ data }: { data: FunnelPoint[] }) {
  return <div style={{ width: '100%', height: 220 }} role="img" aria-label={data.map(d => `${d.name}: ${d.value}`).join(', ')}>
    <ResponsiveContainer>
      <BarChart data={data} margin={{ top: 8, right: 8, bottom: 0, left: -20 }}>
        <CartesianGrid strokeDasharray="3 3" stroke="var(--border)" vertical={false} />
        <XAxis dataKey="name" stroke="var(--muted)" fontSize={12} />
        <YAxis allowDecimals={false} stroke="var(--muted)" fontSize={12} />
        <Tooltip contentStyle={{ background: 'var(--surface)', border: '1px solid var(--border)', borderRadius: 10 }} />
        <Bar dataKey="value" radius={[6, 6, 0, 0]}>{data.map(d => <Cell key={d.name} fill={d.color} />)}</Bar>
      </BarChart>
    </ResponsiveContainer>
  </div>
}
