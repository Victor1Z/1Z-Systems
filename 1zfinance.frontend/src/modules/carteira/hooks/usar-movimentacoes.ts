import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { ativosApi, dashboardCarteiraApi, movimentacoesApi } from '../api'
import type {
  EntradaCorrecaoMovimentacao,
  EntradaNegocio,
  EntradaProvento,
  FiltrosMovimentacao,
  TipoAtivo,
} from '../types'

export function useMovimentacoes(filtros: FiltrosMovimentacao) {
  return useQuery({
    queryKey: chaves.carteira.movimentacoes(filtros),
    queryFn: () => movimentacoesApi.listar(filtros),
  })
}

export function useAtivos(carteiraId?: string) {
  return useQuery({
    queryKey: chaves.carteira.ativos(carteiraId),
    queryFn: () => ativosApi.listar(carteiraId),
    staleTime: 60_000,
  })
}

export function usePosicaoDoAtivo(ativoId: string | null) {
  return useQuery({
    queryKey: chaves.carteira.posicao(ativoId ?? ''),
    queryFn: () => ativosApi.posicao(ativoId as string),
    enabled: Boolean(ativoId),
  })
}

/**
 * Preço sugerido no formulário de lançamento.
 *
 * Só dispara com um código plausível — sem isso, cada tecla digitada viraria uma
 * chamada externa e o limite mensal do provedor iria embora numa tarde. Falha
 * não notifica: preço indisponível é estado normal da tela, e o usuário digita
 * o valor da nota de corretagem, que é o número correto para um negócio já
 * executado.
 */
export function useCotacao(codigo: string, tipoAtivo: TipoAtivo) {
  const normalizado = codigo.trim().toUpperCase()

  return useQuery({
    queryKey: chaves.carteira.cotacao(normalizado, tipoAtivo),
    queryFn: () => dashboardCarteiraApi.cotacao(normalizado, tipoAtivo),
    enabled: normalizado.length >= 4,
    staleTime: 5 * 60_000,
    retry: false,
  })
}

export function useRegistrarNegocio(carteiraId?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaNegocio) => movimentacoesApi.registrar(entrada, carteiraId),
    onSuccess: (movimentacao) => {
      // Um lançamento muda posição, patrimônio, alocação e evolução de uma vez —
      // não há subconjunto de cache que sobreviva a ele.
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      notificar({
        tipo: 'sucesso',
        titulo: `${movimentacao.tipo} de ${movimentacao.codigo} registrada.`,
      })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível registrar a movimentação',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useRegistrarProvento(carteiraId?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaProvento) =>
      movimentacoesApi.registrarProvento(entrada, carteiraId),
    onSuccess: (movimentacao) => {
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      notificar({ tipo: 'sucesso', titulo: `Provento de ${movimentacao.codigo} registrado.` })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível registrar o provento',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useCorrigirMovimentacao(id: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaCorrecaoMovimentacao) => movimentacoesApi.atualizar(id, entrada),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      notificar({ tipo: 'sucesso', titulo: 'Movimentação corrigida.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível corrigir a movimentação',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useExcluirMovimentacao() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => movimentacoesApi.excluir(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      notificar({ tipo: 'sucesso', titulo: 'Movimentação excluída.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível excluir a movimentação',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}
