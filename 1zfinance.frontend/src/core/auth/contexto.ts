import { createContext } from 'react'
import type { CredenciaisLogin, DadosCadastro, UsuarioAutenticado } from './tipos'

export type EstadoSessao = 'carregando' | 'autenticado' | 'anonimo'

export interface ValorContextoAutenticacao {
  usuario: UsuarioAutenticado | null
  estado: EstadoSessao
  entrar: (credenciais: CredenciaisLogin) => Promise<void>
  cadastrar: (dados: DadosCadastro) => Promise<void>
  sair: () => Promise<void>
}

export const ContextoAutenticacao = createContext<ValorContextoAutenticacao | null>(null)
