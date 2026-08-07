/**
 * Usuário autenticado, montado a partir das claims do token do Keycloak.
 *
 * Não espelha mais uma tabela: `core.usuario` no banco da aplicação guarda só o `id` (que é o
 * `sub` daqui) como âncora de chave estrangeira. Nome, e-mail e preferências de perfil são do
 * Keycloak, e é de lá que vêm.
 */
export interface UsuarioAutenticado {
  /** Claim `sub` — mesmo identificador que a API usa como chave de `core.usuario`. */
  id: string
  nome: string
  email: string
  fusoHorario: string
  idioma: string
}
