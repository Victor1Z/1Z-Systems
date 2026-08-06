import { AxiosError } from 'axios'
import type { ProblemDetails } from './tipos'

/**
 * Erro normalizado da API. Toda falha de rede ou de negócio vira uma instância
 * disto antes de chegar em qualquer componente.
 */
export class ErroApi extends Error {
  readonly status: number
  readonly tipo: string
  readonly errosPorCampo: Record<string, string[]>

  constructor(mensagem: string, status: number, tipo: string, errosPorCampo: Record<string, string[]> = {}) {
    super(mensagem)
    this.name = 'ErroApi'
    this.status = status
    this.tipo = tipo
    this.errosPorCampo = errosPorCampo
  }

  get ehValidacao(): boolean {
    return this.status === 400 || this.status === 422
  }

  get ehNaoAutenticado(): boolean {
    return this.status === 401
  }

  get ehNaoAutorizado(): boolean {
    return this.status === 403
  }

  get ehNaoEncontrado(): boolean {
    return this.status === 404
  }

  get ehFalhaDeRede(): boolean {
    return this.status === 0
  }
}

const MENSAGENS_POR_STATUS: Record<number, string> = {
  0: 'Não foi possível falar com o servidor. Verifique sua conexão.',
  401: 'Sua sessão expirou. Entre novamente.',
  403: 'Você não tem permissão para executar esta ação.',
  404: 'Registro não encontrado.',
  409: 'Esta operação conflita com o estado atual do registro.',
  422: 'Os dados informados são inválidos.',
  500: 'Erro inesperado no servidor. Tente novamente em instantes.',
}

export function normalizarErro(erro: unknown): ErroApi {
  if (erro instanceof ErroApi) {
    return erro
  }

  if (erro instanceof AxiosError) {
    const status = erro.response?.status ?? 0
    const corpo = erro.response?.data as ProblemDetails | undefined

    return new ErroApi(
      corpo?.title ?? MENSAGENS_POR_STATUS[status] ?? erro.message,
      status,
      corpo?.type ?? (status === 0 ? 'network_error' : 'unknown_error'),
      corpo?.errors ?? {},
    )
  }

  if (erro instanceof Error) {
    return new ErroApi(erro.message, 0, 'unknown_error')
  }

  return new ErroApi('Erro desconhecido.', 0, 'unknown_error')
}

/**
 * Traduz os erros de campo do backend para o formato do React Hook Form.
 * O backend é a autoridade de validação — o Zod no cliente só antecipa o óbvio.
 */
export function aplicarErrosNoFormulario<TCampo extends string>(
  erro: ErroApi,
  definirErro: (campo: TCampo, erro: { type: string; message: string }) => void,
): boolean {
  const campos = Object.entries(erro.errosPorCampo)
  if (campos.length === 0) {
    return false
  }

  for (const [campo, mensagens] of campos) {
    definirErro(paraCaminhoDoFormulario(campo) as TCampo, {
      type: 'servidor',
      message: mensagens[0] ?? 'Valor inválido.',
    })
  }
  return true
}

/** `ValorPrevisto` / `valorPrevisto` / `Transacao.ValorPrevisto` → `valorPrevisto`. */
function paraCaminhoDoFormulario(campo: string): string {
  return campo
    .split('.')
    .slice(-1)[0]
    .replace(/^[A-Z]/, (letra) => letra.toLowerCase())
}
