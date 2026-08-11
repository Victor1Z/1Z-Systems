import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { dashboardCarteiraApi } from '../api'
import { intervaloDoPeriodo } from '../utils/periodos'
import type { EntradaAlocacao, PeriodoDoDashboard } from '../types'

export function useResumoDaCarteira(carteiraId?: string) {
  return useQuery({
    queryKey: chaves.carteira.resumo(carteiraId),
    queryFn: () => dashboardCarteiraApi.resumo(carteiraId),
    // Curto de propósito: o consolidado depende de cotação, que muda sozinha.
    // O cache pesado fica no backend, onde é compartilhado entre usuários.
    staleTime: 30_000,
  })
}

export function useEvolucaoDaCarteira(periodo: PeriodoDoDashboard, carteiraId?: string) {
  const intervalo = intervaloDoPeriodo(periodo)

  return useQuery({
    queryKey: chaves.carteira.evolucao(carteiraId, periodo),
    queryFn: () => dashboardCarteiraApi.evolucao({ carteiraId, ...intervalo }),
    staleTime: 60_000,
  })
}

export function useAlocacao(carteiraId?: string) {
  return useQuery({
    queryKey: chaves.carteira.alocacao(carteiraId),
    queryFn: () => dashboardCarteiraApi.alocacao(carteiraId),
    staleTime: 60_000,
  })
}

/** Substitui a alocação inteira — classe ausente da lista tem a meta removida. */
export function useDefinirAlocacao(carteiraId?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaAlocacao) =>
      dashboardCarteiraApi.definirAlocacao(entrada, carteiraId),
    onSuccess: () => {
      // Muda o indicador "Comprar?" no consolidado, não só a lista de metas.
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      notificar({ tipo: 'sucesso', titulo: 'Alocação ideal salva.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível salvar a alocação',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}
