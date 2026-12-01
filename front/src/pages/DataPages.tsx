import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '../services/api'
import type { Attendance, Award, Course, Grade, Notification, PageResult, Schedule } from '../types/api'
import { StateView } from '../components/StateView'

function Page<T>({titleKey,path,headers,row}:{titleKey:string;path:string;headers:string[];row:(x:T)=>React.ReactNode[]}){const {t}=useTranslation();const q=useQuery({queryKey:[path],queryFn:()=>api.get<PageResult<T>>(path)});return <div className="content"><h1 className="title">{t(titleKey)}</h1><p className="subtitle">{t('currentData')}</p><StateView loading={q.isLoading} error={q.error} empty={!q.data?.items.length}><div className="table-wrap"><table><thead><tr>{headers.map(x=><th key={x}>{t(x)}</th>)}</tr></thead><tbody>{q.data?.items.map((x,i)=><tr key={i}>{row(x).map((v,j)=><td key={j}>{v}</td>)}</tr>)}</tbody></table></div></StateView></div>}
export const SchedulePage=()=> <Page<Schedule> titleKey="schedule" path="/api/v1/schedules?pageSize=100" headers={['day','time','group','room']} row={x=>[x.dayOfWeek,`${x.startTime.slice(0,5)} — ${x.endTime.slice(0,5)}`,x.groupId.slice(0,8),x.roomId.slice(0,8)]}/>
export const AttendancePage=()=> <Page<Attendance> titleKey="attendance" path="/api/v1/attendance?pageSize=100" headers={['lesson','status','comment']} row={x=>[x.lessonId.slice(0,8),<span className="badge">{x.status}</span>,x.comment??'—']}/>
export const GradesPage=()=> <Page<Grade> titleKey="grades" path="/api/v1/grades?pageSize=100" headers={['assessment','score','grade','averageGpa']} row={x=>[x.assessmentId.slice(0,8),x.score,x.letterGrade??'—',x.gpaPoints??'—']}/>
export const CoursesPage=()=> <Page<Course> titleKey="courses" path="/api/v1/courses?pageSize=100" headers={['course','duration','status','price']} row={x=>[x.name,`${x.durationHours}`,<span className="badge">{x.status}</span>,`${x.price.toLocaleString()} TJS`]}/>
export const AwardsPage=()=> <Page<Award> titleKey="awards" path="/api/v1/awards?pageSize=100" headers={['title','type','date','description']} row={x=>[x.title,x.type,x.awardedOn,x.description??'—']}/>
export const NotificationsPage=()=> {const {t}=useTranslation();return <Page<Notification> titleKey="notifications" path="/api/v1/notifications?pageSize=100" headers={['message','date','readState']} row={x=>[<div><strong>{x.title}</strong><div className="muted">{x.body}</div></div>,new Date(x.createdAt).toLocaleString(),x.readAt?t('read'):t('new')]}/>}
export const GroupsPage=()=> {const {t}=useTranslation();return <div className="content"><h1 className="title">{t('groups')}</h1><div className="card state" style={{marginTop:22}}>{t('teacherGroupsHint')}</div></div>}
