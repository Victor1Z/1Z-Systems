import Keycloak from 'keycloak-js'
import { configuracao } from '@/app/configuration'
import type { UsuarioAutenticado } from './tipos'

/**
 * Instância única do cliente Keycloak.
 *
 * O fluxo é **Authorization Code + PKCE puro no navegador**: a API não intermedeia a troca de
 * token e não existe BFF. O `keycloak-js` redireciona para o Keycloak, recebe o `code` de volta
 * na URL e o troca por tokens direto com o realm.
 *
 * **Trade-off assumido:** os tokens ficam na memória do JavaScript, não em cookie `HttpOnly` como
 * no desenho anterior. Um XSS que execute nesta origem consegue lê-los. É o modelo padrão de SPA
 * do Keycloak e a decisão foi tomada com esse custo à vista; as mitigações são token de acesso
 * curto (15 minutos, configurado no realm), rotação de refresh token (`revokeRefreshToken` no
 * realm) e a sanitização que o React já dá por padrão ao escapar tudo que renderiza.
 */
export const keycloak = new Keycloak({
  url: configuracao.keycloak.url,
  realm: configuracao.keycloak.realm,
  clientId: configuracao.keycloak.clientId,
})

/**
 * Margem de renovação, em segundos.
 *
 * `updateToken` só troca o token se ele for expirar dentro desta janela. Trinta segundos cobrem
 * o tempo de rede da requisição que está prestes a sair — sem isso, um token com meio segundo de
 * vida passaria na checagem e chegaria expirado na API.
 */
const MARGEM_DE_RENOVACAO = 30

/**
 * Devolve um token válido, renovando se estiver perto de expirar.
 *
 * É o substituto do interceptor de 401 que existia em `cliente-http.ts`: em vez de deixar a
 * requisição falhar para só então renovar, renova antes de mandar. O `keycloak-js` já garante que
 * chamadas concorrentes compartilhem uma única renovação, que era o outro trabalho do interceptor.
 *
 * Lança se a renovação falhar (refresh token expirado, sessão encerrada no Keycloak, usuário
 * desabilitado) — quem chama decide entre reautenticar e desistir.
 */
export async function obterTokenValido(): Promise<string | undefined> {
  if (!keycloak.authenticated) {
    return undefined
  }

  await keycloak.updateToken(MARGEM_DE_RENOVACAO)

  return keycloak.token
}

/**
 * Monta o usuário a partir das claims do token.
 *
 * Não há chamada à API para isto: desde a troca do provedor de identidade, nome e e-mail vivem no
 * Keycloak e o banco da aplicação não os duplica mais. O `sub` é o mesmo identificador que a API
 * usa como chave de `core.usuario`.
 */
export function usuarioDoToken(): UsuarioAutenticado | null {
  const claims = keycloak.tokenParsed

  if (!claims?.sub) {
    return null
  }

  return {
    id: claims.sub,
    nome: claims.name ?? claims.preferred_username ?? '',
    email: claims.email ?? '',
    // `zoneinfo` e `locale` são claims padrão do OIDC, mas o Keycloak só as emite quando o
    // usuário as preenche. O padrão da plataforma cobre o caso comum (D-003).
    fusoHorario: claims.zoneinfo ?? 'America/Sao_Paulo',
    idioma: claims.locale ?? 'pt-BR',
  }
}
