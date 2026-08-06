/** Espelha `CoreUsuario` — ver [[00 - Visão Geral]] §Modelo de dados do núcleo. */
export interface UsuarioAutenticado {
  id: string
  nome: string
  email: string
  fusoHorario: string
  idioma: string
  status: StatusUsuario
  dataCriacao: string
}

export type StatusUsuario = 'Ativo' | 'Inativo' | 'Bloqueado' | 'PendenteConfirmacao'

export interface CredenciaisLogin {
  email: string
  senha: string
}

export interface DadosCadastro {
  nome: string
  email: string
  senha: string
}

/**
 * O refresh token não aparece aqui de propósito: ele viaja em cookie `HttpOnly`
 * e nunca é exposto ao JavaScript.
 */
export interface RespostaSessao {
  accessToken: string
  expiraEm: number
  usuario: UsuarioAutenticado
}
