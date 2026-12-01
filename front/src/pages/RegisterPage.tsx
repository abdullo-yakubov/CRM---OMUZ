import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useQuery } from '@tanstack/react-query'
import { GraduationCap } from 'lucide-react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import { api } from '../services/api'
import { useAppSelector } from '../store'
import type { BranchOption } from '../types/api'
import { useTranslation } from 'react-i18next'
import { Preferences } from '../components/Preferences'

type Form={firstName:string;lastName:string;email:string;phone:string;branchId:string;password:string;confirmPassword:string}

export function RegisterPage(){
  const {t}=useTranslation();const user=useAppSelector(x=>x.auth.user);const navigate=useNavigate();const [error,setError]=useState('');
  const branches=useQuery({queryKey:['registration-options'],queryFn:()=>api.get<BranchOption[]>('/api/v1/auth/registration-options')})
  const {register,handleSubmit,watch,formState:{isSubmitting,errors}}=useForm<Form>()
  if(user)return <Navigate to="/" replace/>
  const submit=async(data:Form)=>{setError('');try{await api.register({firstName:data.firstName,lastName:data.lastName,email:data.email,phone:data.phone||undefined,password:data.password,branchId:data.branchId});navigate('/login?registered=1',{replace:true})}catch(e){setError(e instanceof Error?e.message:'Не удалось зарегистрироваться')}}
  return <div className="login-page"><Preferences floating/><section className="login-art"><div className="brand"><span className="brand-mark"><GraduationCap/></span> Omuz</div><p className="login-quote">{t('registerTitle')} — Omuz.</p><p className="muted">{t('registerHint')}</p></section><section className="login-panel register-panel"><form className="login-form" onSubmit={handleSubmit(submit)}><div className="brand compact-brand"><span className="brand-mark"><GraduationCap/></span> Omuz</div><h1>{t('registerTitle')}</h1><p className="muted">{t('registerHint')}</p>{error&&<div className="error" role="alert">{error}</div>}<div className="form-grid"><div className="field"><label htmlFor="firstName">{t('firstName')}</label><input id="firstName" autoComplete="given-name" {...register('firstName',{required:true})}/>{errors.firstName&&<small className="field-error">{t('firstName')}</small>}</div><div className="field"><label htmlFor="lastName">{t('lastName')}</label><input id="lastName" autoComplete="family-name" {...register('lastName',{required:true})}/>{errors.lastName&&<small className="field-error">{t('lastName')}</small>}</div></div><div className="field"><label htmlFor="email">{t('email')}</label><input id="email" type="email" autoComplete="email" {...register('email',{required:true})}/></div><div className="field"><label htmlFor="phone">{t('phone')}</label><input id="phone" type="tel" autoComplete="tel" placeholder="+992…" {...register('phone')}/></div><div className="field"><label htmlFor="branch">{t('branch')}</label><select id="branch" disabled={branches.isLoading} {...register('branchId',{required:true})}><option value="">{t('selectBranch')}</option>{branches.data?.map(x=><option key={x.id} value={x.id}>{x.name} ({x.code})</option>)}</select></div><div className="form-grid"><div className="field"><label htmlFor="newPassword">{t('password')}</label><input id="newPassword" type="password" autoComplete="new-password" {...register('password',{required:true,minLength:10,pattern:/^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{10,}$/})}/>{errors.password&&<small className="field-error">{t('passwordRules')}</small>}</div><div className="field"><label htmlFor="confirmPassword">{t('confirmPassword')}</label><input id="confirmPassword" type="password" autoComplete="new-password" {...register('confirmPassword',{validate:x=>x===watch('password')})}/>{errors.confirmPassword&&<small className="field-error">{t('passwordMismatch')}</small>}</div></div><p className="password-hint">{t('passwordRules')}</p><button className="primary-button" disabled={isSubmitting||branches.isLoading}>{isSubmitting?t('creating'):t('register')}</button><p className="auth-switch">{t('haveAccount')} <Link to="/login">{t('login')}</Link></p></form></section></div>
}
