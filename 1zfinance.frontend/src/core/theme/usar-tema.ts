import { useContext } from 'react'
import { ContextoTema, type ValorContextoTema } from './contexto'

export function useTema(): ValorContextoTema {
  const contexto = useContext(ContextoTema)

  if (!contexto) {
    throw new Error('useTema precisa estar dentro de <ProvedorTema>.')
  }

  return contexto
}
