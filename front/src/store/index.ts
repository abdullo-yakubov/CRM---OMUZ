import { configureStore, createSlice, type PayloadAction } from '@reduxjs/toolkit'
import { useDispatch, useSelector } from 'react-redux'
import type { UserInfo } from '../types/api'

type AuthState = { user: UserInfo | null; ready: boolean }
const auth = createSlice({ name: 'auth', initialState: { user: null, ready: false } as AuthState, reducers: {
  setUser: (state, action: PayloadAction<UserInfo | null>) => { state.user = action.payload; state.ready = true },
  setReady: state => { state.ready = true }
}})
export const { setUser, setReady } = auth.actions
export const store = configureStore({ reducer: { auth: auth.reducer } })
export type RootState = ReturnType<typeof store.getState>
export type AppDispatch = typeof store.dispatch
export const useAppDispatch = useDispatch.withTypes<AppDispatch>()
export const useAppSelector = useSelector.withTypes<RootState>()
