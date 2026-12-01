import { Moon, Sun } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'

type Theme='dark'|'light'
export function Preferences({floating=false}:{floating?:boolean}){
  const {i18n,t}=useTranslation();const [theme,setTheme]=useState<Theme>(()=>(localStorage.getItem('omuz-theme') as Theme)||'dark')
  useEffect(()=>{document.documentElement.dataset.theme=theme;localStorage.setItem('omuz-theme',theme);document.documentElement.style.colorScheme=theme},[theme])
  return <div className={`preferences ${floating?'preferences-floating':''}`}><select className="language" value={i18n.language} onChange={e=>i18n.changeLanguage(e.target.value)} aria-label={t('language')}><option value="ru">RU</option><option value="en">EN</option><option value="tg">TJ</option></select><button type="button" className="icon-button" onClick={()=>setTheme(x=>x==='dark'?'light':'dark')} aria-label={`${t('theme')}: ${t(theme)}`}>{theme==='dark'?<Sun size={18}/>:<Moon size={18}/>}</button></div>
}
