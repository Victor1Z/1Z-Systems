import { useContext } from 'react'
import { ContextoNotificacoes, type ValorContextoNotificacoes } from './contexto'

export function useNotificacoes(): ValorContextoNotificacoes {
  const contexto = useContext(ContextoNotificacoes)

  if (!contexto) {
    throw new Error('useNotificacoes precisa estar dentro de <ProvedorNotificacoes>.')
  }

  return contexto
}
