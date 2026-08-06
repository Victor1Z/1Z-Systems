import { describe, expect, it } from 'vitest'
import { montarArvore } from './usar-categorias'
import type { Categoria } from '../types'

function categoria(id: string, nome: string, paiId: string | null = null): Categoria {
  return {
    id,
    categoriaPaiId: paiId,
    nome,
    tipoCategoria: 'Despesa',
    cor: '#2a78d6',
    icone: null,
    ativa: true,
  }
}

describe('montarArvore', () => {
  it('aninha as filhas sob a categoria-pai', () => {
    const arvore = montarArvore([
      categoria('1', 'Alimentação'),
      categoria('2', 'Supermercado', '1'),
      categoria('3', 'Delivery', '1'),
    ])

    expect(arvore).toHaveLength(1)
    expect(arvore[0].nome).toBe('Alimentação')
    expect(arvore[0].filhas.map((filha) => filha.nome)).toEqual(['Delivery', 'Supermercado'])
  })

  it('ordena alfabeticamente respeitando acentuação', () => {
    const arvore = montarArvore([
      categoria('1', 'Transporte'),
      categoria('2', 'Água'),
      categoria('3', 'Moradia'),
    ])

    expect(arvore.map((item) => item.nome)).toEqual(['Água', 'Moradia', 'Transporte'])
  })

  it('sobe para a raiz a categoria cujo pai foi filtrado fora', () => {
    // Acontece ao listar só um tipo: a filha não pode desaparecer da tela.
    const arvore = montarArvore([categoria('2', 'Supermercado', 'pai-ausente')])

    expect(arvore).toHaveLength(1)
    expect(arvore[0].nome).toBe('Supermercado')
  })

  it('devolve lista vazia sem categorias', () => {
    expect(montarArvore([])).toEqual([])
  })
})
