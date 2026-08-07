import axios, { AxiosError, type AxiosInstance, type AxiosRequestConfig } from 'axios'
import { configuracao } from '@/app/configuration'
import { keycloak, obterTokenValido } from '@/core/auth/keycloak'
import { normalizarErro } from './erros'
import type { RespostaEnvelopada } from './tipos'

export const axiosInstance: AxiosInstance = axios.create({
  baseURL: `${configuracao.api.url}${configuracao.api.prefixo}`,
  timeout: 20_000,
  // Sem `withCredentials`: não há mais cookie de refresh para trafegar até a API. A credencial
  // é o cabeçalho Authorization, e só.
  headers: { 'Content-Type': 'application/json' },
})

/**
 * Renova **antes** de mandar, em vez de reagir a um 401.
 *
 * O desenho anterior deixava a requisição falhar para então renovar e repetir — precisava de
 * controle de retentativa, de uma trava contra renovações simultâneas e de uma marca para as
 * rotas de sessão não entrarem em laço. O `keycloak-js` resolve os três: `updateToken` não faz
 * nada se o token ainda tem validade, e chamadas concorrentes compartilham uma única renovação.
 *
 * Falhar aqui significa refresh token expirado ou sessão encerrada no realm. A requisição segue
 * sem `Authorization` e a API responde 401 — que é o resultado correto, e o `onAuthLogout` do
 * provedor cuida de derrubar a sessão local.
 */
axiosInstance.interceptors.request.use(async (config) => {
  try {
    const token = await obterTokenValido()
    if (token) {
      config.headers.Authorization = `Bearer ${token}`
    }
  } catch {
    keycloak.clearToken()
  }

  return config
})

axiosInstance.interceptors.response.use(
  (resposta) => resposta,
  (erro: AxiosError) => Promise.reject(normalizarErro(erro)),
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
