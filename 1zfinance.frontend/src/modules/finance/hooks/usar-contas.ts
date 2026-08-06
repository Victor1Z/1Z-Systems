import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { contasApi } from '../api'
import type { EntradaConta } from '../types'

export function useContas() {
  return useQuery({
    queryKey: chaves.finance.contas(),
    queryFn: contasApi.listar,
    staleTime: 60_000,
  })
}

export function useSaldoConta(contaId: string | null) {
  return useQuery({
    queryKey: chaves.finance.saldoConta(contaId ?? ''),
    queryFn: () => contasApi.saldo(contaId as string),
    enabled: Boolean(contaId),
  })
}

export function useSalvarConta(id?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaConta) =>
      id ? contasApi.atualizar(id, entrada) : contasApi.criar(entrada),
    onSuccess: (conta) => {
      // Mexer em conta muda saldo, dashboard e listagem de transações.
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
      notificar({ tipo: 'sucesso', titulo: `Conta "${conta.nome}" salva.` })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível salvar a conta',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useExcluirConta() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => contasApi.excluir(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
      notificar({ tipo: 'sucesso', titulo: 'Conta excluída.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível excluir a conta',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}
