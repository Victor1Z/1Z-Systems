import axios, {
  AxiosError,
  type AxiosInstance,
  type AxiosRequestConfig,
  type InternalAxiosRequestConfig,
} from 'axios'
import { configuracao } from '@/app/configuration'
import {
  definirAccessToken,
  limparAccessToken,
  obterAccessToken,
} from '@/core/auth/armazenamento-token'
import { normalizarErro } from './erros'
import type { RespostaEnvelopada } from './tipos'

declare module 'axios' {
  export interface AxiosRequestConfig {
    /** Marca interna do interceptor: esta requisição já foi retentada uma vez. */
    _jaTentouRenovar?: boolean
    /** Rotas de sessão não devem disparar o fluxo de renovação. */
    _ignorarRenovacao?: boolean
  }
}

type ConfigComRetentativa = InternalAxiosRequestConfig

export const axiosInstance: AxiosInstance = axios.create({
  baseURL: `${configuracao.api.url}${configuracao.api.prefixo}`,
  timeout: 20_000,
  // Necessário para o cookie HttpOnly do refresh token trafegar.
  withCredentials: true,
  headers: { 'Content-Type': 'application/json' },
})

axiosInstance.interceptors.request.use((config) => {
  const token = obterAccessToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

/**
 * Uma única renovação em andamento por vez: se cinco requisições tomarem 401
 * simultaneamente, todas aguardam a mesma promessa em vez de disparar cinco
 * refreshes (o que invalidaria o token umas das outras).
 */
let renovacaoEmAndamento: Promise<string> | null = null

async function renovarSessao(): Promise<string> {
  renovacaoEmAndamento ??= axios
    .post<RespostaEnvelopada<{ accessToken: string }>>(
      `${configuracao.api.url}${configuracao.api.prefixo}/core/sessao/renovar`,
      {},
      { withCredentials: true },
    )
    .then((resposta) => {
      const token = resposta.data.data.accessToken
      definirAccessToken(token)
      return token
    })
    .finally(() => {
      renovacaoEmAndamento = null
    })

  return renovacaoEmAndamento
}

axiosInstance.interceptors.response.use(
  (resposta) => resposta,
  async (erro: AxiosError) => {
    const original = erro.config as ConfigComRetentativa | undefined

    const podeRenovar =
      erro.response?.status === 401 &&
      original !== undefined &&
      !original._jaTentouRenovar &&
      !original._ignorarRenovacao

    if (podeRenovar) {
      original._jaTentouRenovar = true
      try {
        const token = await renovarSessao()
        original.headers.Authorization = `Bearer ${token}`
        return axiosInstance(original)
      } catch {
        limparAccessToken()
      }
    }

    return Promise.reject(normalizarErro(erro))
  },
)

/**
 * Desembrulha o envelope `{ data: ... }` das respostas de sucesso.
 * Respostas 204 (sem corpo) devolvem `undefined` tipado como `T`.
 */
function desembrulhar<T>(corpo: RespostaEnvelopada<T> | undefined): T {
  return (corpo?.data ?? undefined) as T
}

export const clienteHttp = {
  async get<T>(url: string, config?: AxiosRequestConfig): Promise<T> {
    const { data } = await axiosInstance.get<RespostaEnvelopada<T>>(url, config)
    return desembrulhar(data)
  },

  async post<T>(url: string, corpo?: unknown, config?: AxiosRequestConfig): Promise<T> {
    const { data } = await axiosInstance.post<RespostaEnvelopada<T>>(url, corpo, config)
    return desembrulhar(data)
  },

  async put<T>(url: string, corpo?: unknown, config?: AxiosRequestConfig): Promise<T> {
    const { data } = await axiosInstance.put<RespostaEnvelopada<T>>(url, corpo, config)
    return desembrulhar(data)
  },

  async patch<T>(url: string, corpo?: unknown, config?: AxiosRequestConfig): Promise<T> {
    const { data } = await axiosInstance.patch<RespostaEnvelopada<T>>(url, corpo, config)
    return desembrulhar(data)
  },

  async delete<T = void>(url: string, config?: AxiosRequestConfig): Promise<T> {
    const { data } = await axiosInstance.delete<RespostaEnvelopada<T>>(url, config)
    return desembrulhar(data)
  },
}
