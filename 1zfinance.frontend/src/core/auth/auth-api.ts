import { clienteHttp } from '@/core/api/cliente-http'
import type {
  CredenciaisLogin,
  DadosCadastro,
  RespostaSessao,
  UsuarioAutenticado,
} from './tipos'

export const authApi = {
  entrar: (credenciais: CredenciaisLogin) =>
    // Um 401 aqui é "senha errada", não "sessão expirada": não renovar.
    clienteHttp.post<RespostaSessao>('/core/sessao', credenciais, { _ignorarRenovacao: true }),

  cadastrar: (dados: DadosCadastro) =>
    clienteHttp.post<RespostaSessao>('/core/usuarios', dados),

  sair: () => clienteHttp.delete('/core/sessao'),

  /** Recupera a sessão no carregamento da página usando o cookie de refresh. */
  renovar: () => clienteHttp.post<RespostaSessao>('/core/sessao/renovar'),

  usuarioAtual: () => clienteHttp.get<UsuarioAutenticado>('/core/usuarios/eu'),

  solicitarRecuperacaoSenha: (email: string) =>
    clienteHttp.post<void>('/core/senha/recuperacao', { email }),
}
