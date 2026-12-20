import { useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { Award, Bell, BookOpen, Funnel, ShieldAlert, CalendarDays, ChartNoAxesCombined, CheckCircle2, GraduationCap, LogOut, Menu, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useAppDispatch, useAppSelector, setUser } from '../store'
import { api, setAccessToken } from '../services/api'
import { Preferences } from '../components/Preferences'
import { CommandPalette } from '../components/CommandPalette'

const items = [
  ['dashboard', '/', ChartNoAxesCombined], ['schedule','/schedule',CalendarDays], ['attendance','/attendance',CheckCircle2],
  ['grades','/grades',GraduationCap], ['courses','/courses',BookOpen], ['awards','/awards',Award], ['notifications','/notifications',Bell]
] as const

export function PortalLayout() {
  const [open,setOpen]=useState(false); const [collapsed,setCollapsed]=useState(()=>localStorage.getItem('omuz-sidebar-collapsed')==='true'); const {t}=useTranslation(); const user=useAppSelector(x=>x.auth.user); const dispatch=useAppDispatch(); const navigate=useNavigate();
  const teacher=user?.roles.includes('Teacher'); const staff=user?.roles.some(r=>['SuperAdmin','Admin','Manager'].includes(r))
  const paletteItems=[...items.map(([key,to])=>({key,to})),...(teacher?[{key:'groups',to:'/groups'}]:[]),...(staff?[{key:'leads',to:'/leads'},{key:'risk',to:'/risk'}]:[])]
  const logout=async()=>{try{await api.logout()}finally{setAccessToken(null);dispatch(setUser(null));navigate('/login')}}
  const toggleMenu=()=>{if(window.matchMedia('(max-width:760px)').matches)setOpen(value=>!value);else setCollapsed(value=>{const next=!value;localStorage.setItem('omuz-sidebar-collapsed',String(next));return next})}
  return <div className={`app ${collapsed?'sidebar-collapsed':''}`}>
    <aside className={`sidebar ${open?'open':''}`}>
      <div className="brand"><span className="brand-mark"><GraduationCap size={21}/></span> Omuz</div>
      <nav className="nav" aria-label="Основная навигация">
        {items.map(([key,to,Icon])=><NavLink key={key} to={to} end={to==='/'} onClick={()=>setOpen(false)}><Icon size={19}/>{t(key)}</NavLink>)}
        {teacher&&<NavLink to="/groups"><UsersRound size={19}/>{t('groups')}</NavLink>}
        {staff&&<><NavLink to="/leads" onClick={()=>setOpen(false)}><Funnel size={19}/>{t('leads')}</NavLink><NavLink to="/risk" onClick={()=>setOpen(false)}><ShieldAlert size={19}/>{t('risk')}</NavLink></>}
      </nav>
      <div className="sidebar-footer">
        <div className="user-mini"><div className="avatar">{user?.userName?.[0]?.toUpperCase()??'U'}</div><div style={{minWidth:0}}><div style={{fontWeight:700,fontSize:13,overflow:'hidden',textOverflow:'ellipsis'}}>{user?.userName}</div><div className="muted" style={{fontSize:11}}>{user?.roles[0]}</div></div></div>
        <button className="icon-button" style={{width:'100%',marginTop:8}} onClick={logout}><LogOut size={16}/> {t('logout')}</button>
      </div>
    </aside>
    <main className="main">
      <header className="topbar"><div className="actions"><button className="icon-button menu-toggle" type="button" aria-label="Menu" aria-expanded={open} aria-pressed={collapsed} onClick={toggleMenu}><Menu size={20}/></button></div><div className="actions"><Preferences/><button className="icon-button" type="button" aria-label={t('notifications')} onClick={()=>navigate('/notifications')}><Bell size={19}/></button></div></header>
      <Outlet/>
      <CommandPalette items={paletteItems}/>
    </main>
  </div>
}
