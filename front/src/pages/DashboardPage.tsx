import { useQuery } from '@tanstack/react-query'
import { Award, BookOpen, CalendarCheck2, ChartNoAxesCombined } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { api } from '../services/api'
import { StatCard } from '../components/StatCard'
import { StateView } from '../components/StateView'

type PortalDashboard={activeCourses:number;averageGpa:number;attendancePercent:number;achievements:number;todaySchedule:{id:string;startTime:string;endTime:string;courseName:string;groupName:string;roomName:string}[];courseProgress:{id:string;name:string;percent:number}[]}

export function DashboardPage(){
  const {t}=useTranslation(); const dashboard=useQuery({queryKey:['portal-dashboard'],queryFn:()=>api.get<PortalDashboard>('/api/v1/portal/dashboard'),refetchOnWindowFocus:true})
  const data=dashboard.data
  return <div className="content"><h1 className="title">{t('welcome')} 👋</h1><p className="subtitle">{t('overview')}</p><div className="grid-4"><StatCard icon={BookOpen} value={data?.activeCourses??'—'} label={t('activeCourses')}/><StatCard icon={ChartNoAxesCombined} value={data?.averageGpa.toFixed(2)??'—'} label={t('averageGpa')} color="#22c55e"/><StatCard icon={CalendarCheck2} value={data?`${data.attendancePercent}%`:'—'} label={t('attendance')} color="#f59e0b"/><StatCard icon={Award} value={data?.achievements??'—'} label={t('achievements')} color="#ec4899"/></div><div className="layout-2"><section className="card"><div className="card-title"><h2>{t('today')}: {t('schedule')}</h2><span className="badge">{data?.todaySchedule.length??0}</span></div><StateView loading={dashboard.isLoading} error={dashboard.error} empty={!data?.todaySchedule.length}>{data?.todaySchedule.map((x,i)=><div className="schedule-row" key={x.id}><strong>{x.startTime.slice(0,5)}</strong><span className="schedule-line" style={{background:['#6366f1','#22c55e','#f59e0b','#ec4899'][i%4]}}/><div><strong>{x.courseName}</strong><div className="muted" style={{fontSize:12,marginTop:4}}>{t('group')}: {x.groupName}</div></div><span className="badge">{x.roomName}</span></div>)}</StateView></section><section className="card"><div className="card-title"><h2>{t('courseProgress')}</h2></div><StateView loading={dashboard.isLoading} error={dashboard.error} empty={!data?.courseProgress.length}>{data?.courseProgress.map(x=><div className="course-progress" key={x.id}><div style={{display:'flex',justifyContent:'space-between',marginBottom:9}}><strong style={{fontSize:14}}>{x.name}</strong><span className="muted">{x.percent}%</span></div><div className="progress"><span style={{width:`${Math.min(100,Math.max(0,x.percent))}%`}}/></div></div>)}</StateView></section></div></div>
}
