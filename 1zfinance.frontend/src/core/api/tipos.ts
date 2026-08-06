/**
 * Contratos de transporte da API — ver [[02 - Stack Tecnológica]] §Padrão de resposta.
 *
 * Atenção à assimetria conhecida (Análise Crítica §R-09): sucesso vem envelopado
 * em `data`, erro (ProblemDetails) não vem. O cliente HTTP normaliza os dois lados
 * para que nenhuma tela precise saber disso.
 */

export interface RespostaEnvelopada<T> {
  data: T
}

export interface ProblemDetails {
  type: string
  title: string
  status: number
  detail?: string
  instance?: string
  /** Presente em `validation_error`: campo → lista de mensagens. */
  errors?: Record<string, string[]>
}

/** Paginação padrão das listagens. */
export interface PaginaDe<T> {
  itens: T[]
  pagina: number
  tamanhoPagina: number
  total: number
  totalPaginas: number
}

export interface ParametrosPaginacao {
  pagina?: number
  tamanhoPagina?: number
  ordenarPor?: string
  ordem?: 'asc' | 'desc'
}
