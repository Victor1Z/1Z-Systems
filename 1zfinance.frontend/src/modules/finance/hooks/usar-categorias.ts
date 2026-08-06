import { useMemo } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { categoriasApi } from '../api'
import type {
  Categoria,
  CategoriaEmArvore,
  EntradaCategoria,
  TipoCategoria,
} from '../types'

export function useCategorias() {
  return useQuery({
    queryKey: chaves.finance.categorias(),
    queryFn: categoriasApi.listar,
    staleTime: 5 * 60 * 1000,
  })
}

/**
 * Categoria de receita não pode ser usada em despesa
 * ([[01 - 1Z Finance — Conceitos Financeiros]] §Regra de integridade).
 * O formulário de lançamento só oferece as do tipo correspondente.
 */
export function useCategoriasPorTipo(tipo: TipoCategoria | null) {
  const { data, ...resto } = useCategorias()

  const categorias = useMemo(() => {
    const todas = data ?? []
    const ativas = todas.filter((categoria) => categoria.ativa)
    return tipo ? ativas.filter((categoria) => categoria.tipoCategoria === tipo) : ativas
  }, [data, tipo])

  return { categorias, ...resto }
}

/** Monta a hierarquia a partir de `categoriaPaiId` (auto-relacionamento). */
export function useCategoriasEmArvore(tipo?: TipoCategoria) {
  const { data, ...resto } = useCategorias()

  const arvore = useMemo(() => {
    const categorias = (data ?? []).filter(
      (categoria) => !tipo || categoria.tipoCategoria === tipo,
    )
    return montarArvore(categorias)
  }, [data, tipo])

  return { arvore, ...resto }
}

export function montarArvore(categorias: Categoria[]): CategoriaEmArvore[] {
  const porId = new Map<string, CategoriaEmArvore>(
    categorias.map((categoria) => [categoria.id, { ...categoria, filhas: [] }]),
  )
  const raizes: CategoriaEmArvore[] = []

  for (const categoria of porId.values()) {
    const pai = categoria.categoriaPaiId ? porId.get(categoria.categoriaPaiId) : undefined
    // Categoria cujo pai foi filtrado fora sobe para a raiz, em vez de sumir.
    if (pai) {
      pai.filhas.push(categoria)
    } else {
      raizes.push(categoria)
    }
  }

  const ordenar = (lista: CategoriaEmArvore[]) => {
    lista.sort((a, b) => a.nome.localeCompare(b.nome, 'pt-BR'))
    lista.forEach((item) => ordenar(item.filhas))
  }
  ordenar(raizes)

  return raizes
}

export function useSalvarCategoria(id?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaCategoria) =>
      id ? categoriasApi.atualizar(id, entrada) : categoriasApi.criar(entrada),
    onSuccess: (categoria) => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })
      notificar({ tipo: 'sucesso', titulo: `Categoria "${categoria.nome}" salva.` })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível salvar a categoria',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}
