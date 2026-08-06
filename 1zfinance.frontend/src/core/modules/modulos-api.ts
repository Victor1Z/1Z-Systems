import { clienteHttp } from '@/core/api/cliente-http'
import type { CodigoModulo } from './tipos'

/** Espelha `CoreModulo` + `CoreUsuarioModulo` — ver [[00 - Visão Geral]]. */
export interface ModuloUsuario {
  id: string
  codigo: CodigoModulo
  nome: string
  descricao: string
  versao: string
  ativo: boolean
  dataAtivacao: string | null
}

export const modulosApi = {
  listar: () => clienteHttp.get<ModuloUsuario[]>('/core/modulos'),

  alternar: (codigo: CodigoModulo, ativo: boolean) =>
    clienteHttp.put<ModuloUsuario>(`/core/modulos/${codigo}`, { ativo }),
}
