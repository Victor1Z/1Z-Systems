import { clienteHttp } from '@/core/api/cliente-http'
import type { PaginaDe } from '@/core/api/tipos'
import type {
  Ativo,
  Carteira,
  Cotacao,
  EntradaAlocacao,
  EntradaAtivo,
  EntradaCarteira,
  EntradaCorrecaoMovimentacao,
  EntradaNegocio,
  EntradaProvento,
  FiltrosMovimentacao,
  MetaDaClasse,
  Movimentacao,
  PontoDeEvolucao,
  Posicao,
  ResumoDaCarteira,
  TipoAtivo,
} from '../types'

/**
 * Camada de acesso à API do 1Z Carteira, sob o prefixo `/api/v1/carteira`
 * (o `/api/v1` é aplicado no `clienteHttp`).
 *
 * Em todo endpoint, `carteiraId` é **opcional**: omitido, o backend resolve a
 * carteira selecionada do usuário (C-06). As telas normalmente omitem — quem
 * passa o id explicitamente é só o seletor de carteira.
 */

export const carteirasApi = {
  listar: () => clienteHttp.get<Carteira[]>('/carteira/carteiras'),
  obter: (id: string) => clienteHttp.get<Carteira>(`/carteira/carteiras/${id}`),
  criar: (entrada: EntradaCarteira) => clienteHttp.post<Carteira>('/carteira/carteiras', entrada),
  atualizar: (id: string, entrada: EntradaCarteira) =>
    clienteHttp.put<Carteira>(`/carteira/carteiras/${id}`, entrada),
  /** Com movimentações, o backend inativa em vez de apagar — o histórico é o ativo do módulo. */
  excluir: (id: string) => clienteHttp.delete(`/carteira/carteiras/${id}`),
  /** Ação de negócio: grava a preferência do usuário, não é edição de campo. */
  selecionar: (id: string) => clienteHttp.post<Carteira>(`/carteira/carteiras/${id}/selecionar`),
}

export const ativosApi = {
  listar: (carteiraId?: string) =>
    clienteHttp.get<Ativo[]>('/carteira/ativos', { params: { carteiraId } }),
  obter: (id: string) => clienteHttp.get<Ativo>(`/carteira/ativos/${id}`),
  /** Posição consolidada — calculada no backend a partir das movimentações. */
  posicao: (id: string) => clienteHttp.get<Posicao>(`/carteira/ativos/${id}/posicao`),
  /** Corrige classe e nome. O código é imutável: é a identidade do papel. */
  atualizar: (id: string, entrada: EntradaAtivo) =>
    clienteHttp.put<Ativo>(`/carteira/ativos/${id}`, entrada),
}

export const movimentacoesApi = {
  listar: (filtros: FiltrosMovimentacao) =>
    clienteHttp.get<PaginaDe<Movimentacao>>('/carteira/movimentacoes', { params: filtros }),

  obter: (id: string) => clienteHttp.get<Movimentacao>(`/carteira/movimentacoes/${id}`),

  /** Compra ou venda. */
  registrar: (entrada: EntradaNegocio, carteiraId?: string) =>
    clienteHttp.post<Movimentacao>('/carteira/movimentacoes', entrada, { params: { carteiraId } }),

  /*
   * Provento tem rota própria porque o payload é outro: um crédito em conta não
   * tem quantidade nem preço unitário, e pedir os dois no mesmo formulário de
   * compra confundiria o lançamento mais comum de quem tem FII.
   */
  registrarProvento: (entrada: EntradaProvento, carteiraId?: string) =>
    clienteHttp.post<Movimentacao>('/carteira/movimentacoes/proventos', entrada, {
      params: { carteiraId },
    }),

  atualizar: (id: string, entrada: EntradaCorrecaoMovimentacao) =>
    clienteHttp.put<Movimentacao>(`/carteira/movimentacoes/${id}`, entrada),

  /** Exclusão física, ao contrário de `finance.transacao` (D-015): lançamento errado nunca aconteceu. */
  excluir: (id: string) => clienteHttp.delete(`/carteira/movimentacoes/${id}`),
}

export const dashboardCarteiraApi = {
  resumo: (carteiraId?: string) =>
    clienteHttp.get<ResumoDaCarteira>('/carteira/dashboard/resumo', { params: { carteiraId } }),

  /** Curva de **custo investido** (C-03), não de patrimônio a mercado. */
  evolucao: (parametros: { carteiraId?: string; desde?: string; ate?: string }) =>
    clienteHttp.get<PontoDeEvolucao[]>('/carteira/dashboard/evolucao', { params: parametros }),

  alocacao: (carteiraId?: string) =>
    clienteHttp.get<MetaDaClasse[]>('/carteira/dashboard/alocacao', { params: { carteiraId } }),

  definirAlocacao: (entrada: EntradaAlocacao, carteiraId?: string) =>
    clienteHttp.put<MetaDaClasse[]>('/carteira/dashboard/alocacao', entrada, {
      params: { carteiraId },
    }),

  /** Preço sugerido no formulário de lançamento. `preco: null` é resposta válida. */
  cotacao: (codigo: string, tipoAtivo: TipoAtivo) =>
    clienteHttp.get<Cotacao>('/carteira/dashboard/cotacao', { params: { codigo, tipoAtivo } }),
}
