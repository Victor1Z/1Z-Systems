import { createContext } from 'react'

export type TipoAviso = 'sucesso' | 'erro' | 'atencao' | 'informacao'

export interface Aviso {
  id: string
  tipo: TipoAviso
  titulo: string
  detalhe?: string
}

export interface ValorContextoNotificacoes {
  avisos: Aviso[]
  notificar: (aviso: Omit<Aviso, 'id'>) => void
  descartar: (id: string) => void
}

export const ContextoNotificacoes = createContext<ValorContextoNotificacoes | null>(null)
