import { clienteHttp } from '@/core/api/cliente-http'
import type { PaginaDe } from '@/core/api/tipos'
import type {
  Categoria,
  ConfirmacaoImportacao,
  Conta,
  EntradaCategoria,
  EntradaConfirmacaoImportacao,
  EntradaConta,
  EntradaLiquidacao,
  EntradaRecorrencia,
  EntradaRegraImportacao,
  EntradaTransacao,
  EntradaTransferencia,
  EscopoRecorrencia,
  FiltrosTransacao,
  GastoPorCategoria,
  Importacao,
  Parcelamento,
  PontoFluxoCaixa,
  PreviaImportacao,
  Recorrencia,
  RegraImportacao,
  ResumoMensal,
  SaldoConta,
  Transacao,
} from '../types'

/**
 * Camada de acesso à API do 1Z Finance.
 * Endpoints conforme [[06 - Telas e API]], sob o prefixo `/api/v1/finance`
 * (aplicado no `clienteHttp`).
 */

export const contasApi = {
  listar: () => clienteHttp.get<Conta[]>('/finance/contas'),
  obter: (id: string) => clienteHttp.get<Conta>(`/finance/contas/${id}`),
  criar: (entrada: EntradaConta) => clienteHttp.post<Conta>('/finance/contas', entrada),
  atualizar: (id: string, entrada: EntradaConta) =>
    clienteHttp.put<Conta>(`/finance/contas/${id}`, entrada),
  excluir: (id: string) => clienteHttp.delete(`/finance/contas/${id}`),
  /** Saldo sempre calculado no backend (D-018) — nunca derivado na tela. */
  saldo: (id: string) => clienteHttp.get<SaldoConta>(`/finance/contas/${id}/saldo`),
}

export const categoriasApi = {
  listar: () => clienteHttp.get<Categoria[]>('/finance/categorias'),
  criar: (entrada: EntradaCategoria) =>
    clienteHttp.post<Categoria>('/finance/categorias', entrada),
  atualizar: (id: string, entrada: EntradaCategoria) =>
    clienteHttp.put<Categoria>(`/finance/categorias/${id}`, entrada),
  excluir: (id: string) => clienteHttp.delete(`/finance/categorias/${id}`),
}

export const transacoesApi = {
  listar: (filtros: FiltrosTransacao) =>
    clienteHttp.get<PaginaDe<Transacao>>('/finance/transacoes', { params: filtros }),
  obter: (id: string) => clienteHttp.get<Transacao>(`/finance/transacoes/${id}`),
  criar: (entrada: EntradaTransacao) =>
    clienteHttp.post<Transacao>('/finance/transacoes', entrada),
  atualizar: (id: string, entrada: EntradaTransacao) =>
    clienteHttp.put<Transacao>(`/finance/transacoes/${id}`, entrada),
  /** Exclusão lógica (D-015): o backend marca `Excluido`, não apaga a linha. */
  excluir: (id: string, motivo?: string) =>
    clienteHttp.delete(`/finance/transacoes/${id}`, { params: { motivo } }),

  /*
   * Ações de negócio, não edição de campo: liquidar define DataLiquidacao,
   * ValorEfetivo e afeta o saldo. Por isso endpoint próprio, não PATCH status.
   */
  liquidar: (id: string, entrada: EntradaLiquidacao) =>
    clienteHttp.post<Transacao>(`/finance/transacoes/${id}/liquidar`, entrada),
  cancelar: (id: string, motivo?: string) =>
    clienteHttp.post<Transacao>(`/finance/transacoes/${id}/cancelar`, { motivo }),
  /** Estorno: `Paga`/`Recebida` → `Pendente` (D-019). */
  estornar: (id: string) => clienteHttp.post<Transacao>(`/finance/transacoes/${id}/estornar`),
  /** Reabertura: `Cancelada` → `Pendente` — cancelada não é terminal (D-019). */
  reabrir: (id: string) => clienteHttp.post<Transacao>(`/finance/transacoes/${id}/reabrir`),
}

export const transferenciasApi = {
  /** Cria o par `TransferenciaSaida` + `TransferenciaEntrada` (D-017). */
  criar: (entrada: EntradaTransferencia) =>
    clienteHttp.post<Transacao[]>('/finance/transferencias', entrada),
}

export const recorrenciasApi = {
  listar: () => clienteHttp.get<Recorrencia[]>('/finance/recorrencias'),
  obter: (id: string) => clienteHttp.get<Recorrencia>(`/finance/recorrencias/${id}`),
  criar: (entrada: EntradaRecorrencia) =>
    clienteHttp.post<Recorrencia>('/finance/recorrencias', entrada),

  /*
   * Editar e excluir série exigem escopo explícito (lacuna L-10):
   * somenteEsta | estaEProximas | todaSerie. Sem isso o backend não sabe se a
   * mudança vale para uma ocorrência ou para a série inteira.
   */
  atualizar: (id: string, entrada: EntradaRecorrencia, escopo: EscopoRecorrencia) =>
    clienteHttp.put<Recorrencia>(`/finance/recorrencias/${id}`, { ...entrada, escopo }),
  excluir: (id: string, escopo: EscopoRecorrencia) =>
    clienteHttp.delete(`/finance/recorrencias/${id}`, { params: { escopo } }),

  encerrar: (id: string) => clienteHttp.post<Recorrencia>(`/finance/recorrencias/${id}/encerrar`),
  /** Dispara a geração híbrida da janela de 12 meses (D-003). Idempotente. */
  gerarOcorrencias: (id: string) =>
    clienteHttp.post<{ geradas: number }>(`/finance/recorrencias/${id}/gerar-ocorrencias`),
}

export const parcelamentosApi = {
  listar: () => clienteHttp.get<Parcelamento[]>('/finance/parcelamentos'),
  antecipar: (id: string, quantidadeParcelas: number) =>
    clienteHttp.post<Parcelamento>(`/finance/parcelamentos/${id}/antecipar`, {
      quantidadeParcelas,
    }),
}

export const importacoesApi = {
  listar: () => clienteHttp.get<Importacao[]>('/finance/importacoes'),
  obter: (id: string) => clienteHttp.get<PreviaImportacao>(`/finance/importacoes/${id}`),

  /*
   * Passos 1 a 4 do fluxo obrigatório (prévia, duplicidade, sugestão de
   * categoria). Não grava lançamento nenhum — devolve o lote pendente.
   *
   * `multipart/form-data`, e não JSON: o conteúdo é binário, e base64 num corpo
   * JSON cresceria o payload em um terço sem ganho. O `Content-Type` é
   * deliberadamente `undefined` para o navegador escrevê-lo com o `boundary`,
   * que ele só conhece na hora de serializar o `FormData`.
   */
  gerarPrevia: (contaId: string, arquivo: File) => {
    const formulario = new FormData()
    formulario.append('contaId', contaId)
    formulario.append('arquivo', arquivo)

    return clienteHttp.post<PreviaImportacao>('/finance/importacoes', formulario, {
      headers: { 'Content-Type': undefined },
    })
  },

  /** Passo 5: aplica os ajustes e grava o lote numa transação de banco só. */
  confirmar: (id: string, entrada: EntradaConfirmacaoImportacao) =>
    clienteHttp.post<ConfirmacaoImportacao>(`/finance/importacoes/${id}/confirmar`, entrada),

  /** Descarta sem gravar. Permanece no histórico como recusado. */
  descartar: (id: string) =>
    clienteHttp.post<Importacao>(`/finance/importacoes/${id}/descartar`),
}

export const regrasImportacaoApi = {
  /** Traz o catálogo de fábrica e as regras do usuário, na ordem de precedência real. */
  listar: () => clienteHttp.get<RegraImportacao[]>('/finance/importacoes/regras'),
  criar: (entrada: EntradaRegraImportacao) =>
    clienteHttp.post<RegraImportacao>('/finance/importacoes/regras', entrada),
  /** Padrão e tipo de correspondência não mudam — para trocá-los, apaga-se e cria-se de novo. */
  atualizar: (id: string, entrada: EntradaRegraImportacao) =>
    clienteHttp.put<RegraImportacao>(`/finance/importacoes/regras/${id}`, entrada),
  excluir: (id: string) => clienteHttp.delete(`/finance/importacoes/regras/${id}`),
}

export const dashboardApi = {
  resumo: (mesReferencia: string) =>
    clienteHttp.get<ResumoMensal>('/finance/dashboard/resumo', { params: { mesReferencia } }),
  fluxoCaixa: (mesReferencia: string) =>
    clienteHttp.get<PontoFluxoCaixa[]>('/finance/dashboard/fluxo-caixa', {
      params: { mesReferencia },
    }),
  gastosPorCategoria: (mesReferencia: string) =>
    clienteHttp.get<GastoPorCategoria[]>('/finance/dashboard/gastos-por-categoria', {
      params: { mesReferencia },
    }),
}
