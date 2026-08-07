import { createContext } from 'react'
import type { UsuarioAutenticado } from './tipos'

export type EstadoSessao = 'carregando' | 'autenticado' | 'anonimo'

export interface ValorContextoAutenticacao {
  usuario: UsuarioAutenticado | null
  estado: EstadoSessao
  /** Redireciona para a tela de login do Keycloak. */
  entrar: () => void
  /** Redireciona para a tela de cadastro do Keycloak. */
  cadastrar: () => void
  /** Encerra a sessão no Keycloak e volta para a aplicação como anônimo. */
  sair: () => Promise<void>
}

export const ContextoAutenticacao = createContext<ValorContextoAutenticacao | null>(null)
