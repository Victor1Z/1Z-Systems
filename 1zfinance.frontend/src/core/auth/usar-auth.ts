import { useContext } from 'react'
import { ContextoAutenticacao, type ValorContextoAutenticacao } from './contexto'

export function useAutenticacao(): ValorContextoAutenticacao {
  const contexto = useContext(ContextoAutenticacao)

  if (!contexto) {
    throw new Error('useAutenticacao precisa estar dentro de <ProvedorAutenticacao>.')
  }

  return contexto
}
