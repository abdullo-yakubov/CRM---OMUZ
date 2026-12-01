import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { GraduationCap } from 'lucide-react'
import { Link, Navigate, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { api, setAccessToken } from '../services/api'
import { setUser, useAppDispatch, useAppSelector } from '../store'
import { useTranslation } from 'react-i18next'
import { Preferences } from '../components/Preferences'

type Form = { userName: string; password: string }
export function LoginPage() {
  const { t } = useTranslation(); const { register, handleSubmit, formState: { isSubmitting } } = useForm<Form>(); const [error, setError] = useState(''); const dispatch = useAppDispatch(); const navigate = useNavigate(); const location = useLocation(); const [params] = useSearchParams(); const user = useAppSelector(x => x.auth.user)
  if (user) return <Navigate to="/" replace />
  const submit = async (data: Form) => { setError(''); try { const auth = await api.login(data.userName, data.password); setAccessToken(auth.accessToken); dispatch(setUser(await api.me())); navigate((location.state as { from?: string })?.from ?? '/', { replace: true }) } catch (e) { setError(e instanceof Error ? e.message : 'Не удалось войти') } }
  return <div className="login-page"><Preferences floating /><section className="login-art"><div className="brand"><span className="brand-mark"><GraduationCap /></span> Omuz</div><p className="login-quote">{t('welcome')} — Omuz.</p><p className="muted">{t('overview')}</p></section><section className="login-panel"><form className="login-form" onSubmit={handleSubmit(submit)}><div className="brand" style={{ margin: '0 0 35px' }}><span className="brand-mark"><GraduationCap /></span> Omuz</div><h1>{t('portal')}</h1><p className="muted">{t('portalHint')}</p>{params.get('registered') && <div className="success" role="status">{t('registered')}</div>}{error && <div className="error" role="alert" style={{ marginTop: 20 }}>{error}</div>}<div className="field"><label htmlFor="login">{t('emailLogin')}</label><input id="login" autoComplete="username" {...register('userName', { required: true })} /></div><div className="field"><label htmlFor="password">{t('password')}</label><input id="password" type="password" autoComplete="current-password" {...register('password', { required: true })} /></div><button className="primary-button" disabled={isSubmitting}>{isSubmitting ? t('signingIn') : t('signIn')}</button><p className="auth-switch">{t('noAccount')} <Link to="/register">{t('register')}</Link></p></form></section></div>
}
