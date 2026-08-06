import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { transacoesApi, transferenciasApi } from '../api'
import type {
  EntradaLiquidacao,
  EntradaTransacao,
  EntradaTransferencia,
  FiltrosTransacao,
} from '../types'

export function useTransacoes(filtros: FiltrosTransacao) {
  return useQuery({
    queryKey: chaves.finance.transacoes(filtros),
    queryFn: () => transacoesApi.listar(filtros),
    placeholderData: (anterior) => anterior, // evita piscar a tabela ao trocar filtro
  })
}

export function useTransacao(id: string | null) {
  return useQuery({
    queryKey: chaves.finance.transacao(id ?? ''),
    queryFn: () => transacoesApi.obter(id as string),
    enabled: Boolean(id),
  })
}

/**
 * Toda mutação de transação invalida o módulo inteiro: saldo, dashboard, fluxo
 * projetado e a própria listagem dependem da mesma ocorrência financeira (D-010).
 * Invalidar por partes aqui só criaria tela dessincronizada.
 */
function useInvalidarFinance() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
}

export function useSalvarTransacao(id?: string) {
  const invalidar = useInvalidarFinance()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaTransacao) =>
      id ? transacoesApi.atualizar(id, entrada) : transacoesApi.criar(entrada),
    onSuccess: (transacao) => {
      invalidar()
      notificar({ tipo: 'sucesso', titulo: `Lançamento "${transacao.descricao}" salvo.` })
    },
    onError: (erro) => {
      // Erros de campo são tratados pelo formulário; aqui só o que sobra.
      if (erro instanceof ErroApi && erro.ehValidacao && Object.keys(erro.errosPorCampo).length) {
        return
      }
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível salvar o lançamento',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

/** Liquidação é sempre do valor total (D-004): não existe pagamento parcial. */
export function useLiquidarTransacao() {
  const invalidar = useInvalidarFinance()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: ({ id, entrada }: { id: string; entrada: EntradaLiquidacao }) =>
      transacoesApi.liquidar(id, entrada),
    onSuccess: (transacao) => {
      invalidar()
      notificar({
        tipo: 'sucesso',
        titulo: transacao.tipoTransacao === 'Receita' ? 'Recebimento registrado.' : 'Pagamento registrado.',
      })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível liquidar o lançamento',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useEstornarTransacao() {
  const invalidar = useInvalidarFinance()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => transacoesApi.estornar(id),
    onSuccess: () => {
      invalidar()
      notificar({ tipo: 'sucesso', titulo: 'Liquidação estornada. O lançamento voltou a Pendente.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível estornar',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useCancelarTransacao() {
  const invalidar = useInvalidarFinance()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: ({ id, motivo }: { id: string; motivo?: string }) =>
      transacoesApi.cancelar(id, motivo),
    onSuccess: () => {
      invalidar()
      notificar({ tipo: 'sucesso', titulo: 'Lançamento cancelado.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível cancelar',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

/** `Cancelada` não é estado terminal — pode voltar para `Pendente` (D-019). */
export function useReabrirTransacao() {
  const invalidar = useInvalidarFinance()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => transacoesApi.reabrir(id),
    onSuccess: () => {
      invalidar()
      notificar({ tipo: 'sucesso', titulo: 'Lançamento reaberto.' })
    },
  })
}

export function useExcluirTransacao() {
  const invalidar = useInvalidarFinance()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: ({ id, motivo }: { id: string; motivo?: string }) =>
      transacoesApi.excluir(id, motivo),
    onSuccess: () => {
      invalidar()
      // Exclusão é lógica (D-015): o registro continua no banco para auditoria.
      notificar({ tipo: 'sucesso', titulo: 'Lançamento excluído.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível excluir',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useCriarTransferencia() {
  const invalidar = useInvalidarFinance()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaTransferencia) => transferenciasApi.criar(entrada),
    onSuccess: () => {
      invalidar()
      notificar({ tipo: 'sucesso', titulo: 'Transferência registrada.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível registrar a transferência',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}
