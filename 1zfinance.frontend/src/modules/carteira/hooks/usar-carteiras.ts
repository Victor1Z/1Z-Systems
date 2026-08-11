import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { carteirasApi } from '../api'
import type { Carteira, EntradaCarteira } from '../types'

export function useCarteiras() {
  return useQuery({
    queryKey: chaves.carteira.carteiras(),
    queryFn: carteirasApi.listar,
    staleTime: 60_000,
  })
}

/**
 * A carteira ativa do usuário. Vem do backend, não de estado local: a seleção
 * mora em `core.preferencia_usuario` (C-06) justamente para acompanhar a pessoa
 * entre máquinas, o que `localStorage` não faria.
 */
export function useCarteiraSelecionada(): Carteira | undefined {
  const { data: carteiras } = useCarteiras()

  return carteiras?.find((carteira) => carteira.selecionada) ?? carteiras?.[0]
}

export function useSalvarCarteira(id?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaCarteira) =>
      id ? carteirasApi.atualizar(id, entrada) : carteirasApi.criar(entrada),
    onSuccess: (carteira) => {
      // Criar já troca a carteira ativa no backend, então o consolidado inteiro
      // muda de contexto — invalidar a raiz é o que mantém as telas coerentes.
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      notificar({ tipo: 'sucesso', titulo: `Carteira "${carteira.nome}" salva.` })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível salvar a carteira',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useSelecionarCarteira() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => carteirasApi.selecionar(id),
    onSuccess: (carteira) => {
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      notificar({ tipo: 'sucesso', titulo: `Carteira "${carteira.nome}" selecionada.` })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível trocar de carteira',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useExcluirCarteira() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => carteirasApi.excluir(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.carteira.raiz })
      // "Excluída" seria impreciso: carteira com histórico é encerrada, não apagada.
      notificar({ tipo: 'sucesso', titulo: 'Carteira removida ou encerrada.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível excluir a carteira',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}
