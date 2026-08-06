import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { recorrenciasApi } from '../api'
import type { EntradaRecorrencia, EscopoRecorrencia } from '../types'

export function useRecorrencias() {
  return useQuery({
    queryKey: chaves.finance.recorrencias(),
    queryFn: recorrenciasApi.listar,
  })
}

export function useSalvarRecorrencia(id?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: ({
      entrada,
      escopo,
    }: {
      entrada: EntradaRecorrencia
      /* Editar série existente sem escopo é ambíguo — ver L-10. */
      escopo: EscopoRecorrencia
    }) =>
      id
        ? recorrenciasApi.atualizar(id, entrada, escopo)
        : recorrenciasApi.criar(entrada),
    onSuccess: (recorrencia) => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
      notificar({ tipo: 'sucesso', titulo: `Recorrência "${recorrencia.descricao}" salva.` })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível salvar a recorrência',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useEncerrarRecorrencia() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => recorrenciasApi.encerrar(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
      notificar({
        tipo: 'sucesso',
        titulo: 'Recorrência encerrada.',
        detalhe: 'As ocorrências já geradas continuam existindo.',
      })
    },
  })
}

/**
 * Dispara a geração da janela de 12 meses (D-003).
 * O job é idempotente: rodar de novo não duplica ocorrência (regra de integridade nº 5).
 */
export function useGerarOcorrencias() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => recorrenciasApi.gerarOcorrencias(id),
    onSuccess: (resultado) => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
      notificar({
        tipo: 'sucesso',
        titulo:
          resultado.geradas > 0
            ? `${resultado.geradas} ocorrência(s) gerada(s).`
            : 'Nenhuma ocorrência nova a gerar.',
      })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Falha ao gerar ocorrências',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useExcluirRecorrencia() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: ({ id, escopo }: { id: string; escopo: EscopoRecorrencia }) =>
      recorrenciasApi.excluir(id, escopo),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
      notificar({ tipo: 'sucesso', titulo: 'Recorrência excluída.' })
    },
  })
}
