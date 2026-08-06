/**
 * Access token vive **apenas em memória**.
 *
 * [[02 - Stack Tecnológica]] §Autenticação: "não armazenar tokens sensíveis em
 * local exposto a scripts (`localStorage`)". A persistência entre recarregamentos
 * é responsabilidade do refresh token, que o backend entrega em cookie
 * `HttpOnly` + `Secure` + `SameSite` — inacessível ao JavaScript.
 */

let accessToken: string | null = null
let aoLimpar: (() => void) | null = null

export function obterAccessToken(): string | null {
  return accessToken
}

export function definirAccessToken(token: string | null): void {
  accessToken = token
}

export function limparAccessToken(): void {
  accessToken = null
  aoLimpar?.()
}

/** Permite ao contexto de autenticação reagir a uma sessão derrubada pelo interceptor. */
export function registrarAoLimparToken(callback: (() => void) | null): void {
  aoLimpar = callback
}
