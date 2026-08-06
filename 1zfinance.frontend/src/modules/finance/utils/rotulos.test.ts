import { describe, expect, it } from 'vitest'
import {
  descreverFrequencia,
  movimentoDoTipo,
  podeCancelar,
  podeEstornar,
  podeLiquidar,
  rotuloLiquidacao,
} from './rotulos'
import type { StatusTransacao } from '../types'

const TODOS_OS_STATUS: StatusTransacao[] = [
  'Prevista',
  'Pendente',
  'Paga',
  'Recebida',
  'Atrasada',
  'Cancelada',
]

/** Regras derivadas da máquina de estados fechada em D-019. */
describe('transições permitidas', () => {
  it('só liquida o que está Pendente ou Atrasada', () => {
    const liquidaveis = TODOS_OS_STATUS.filter(podeLiquidar)
    expect(liquidaveis).toEqual(['Pendente', 'Atrasada'])
  })

  it('só estorna o que já foi liquidado', () => {
    const estornaveis = TODOS_OS_STATUS.filter(podeEstornar)
    expect(estornaveis).toEqual(['Paga', 'Recebida'])
  })

  it('permite cancelar qualquer status ativo, mas não recancelar', () => {
    expect(TODOS_OS_STATUS.filter(podeCancelar)).not.toContain('Cancelada')
    expect(podeCancelar('Paga')).toBe(true)
  })
})

describe('movimentoDoTipo', () => {
  it('classifica receita e despesa', () => {
    expect(movimentoDoTipo('Receita')).toBe('entrada')
    expect(movimentoDoTipo('Despesa')).toBe('saida')
  })

  it('trata as duas pontas da transferência como neutras (D-011)', () => {
    expect(movimentoDoTipo('TransferenciaSaida')).toBe('neutro')
    expect(movimentoDoTipo('TransferenciaEntrada')).toBe('neutro')
  })
})

describe('rotuloLiquidacao', () => {
  it('usa o verbo certo para cada tipo', () => {
    expect(rotuloLiquidacao('Receita')).toBe('Marcar como recebida')
    expect(rotuloLiquidacao('Despesa')).toBe('Marcar como paga')
  })
})

describe('descreverFrequencia', () => {
  it('usa o adjetivo quando o intervalo é 1', () => {
    expect(descreverFrequencia(1, 'Mes')).toBe('Mensal')
    expect(descreverFrequencia(1, 'Ano')).toBe('Anual')
  })

  it('descreve o intervalo quando maior que 1', () => {
    expect(descreverFrequencia(3, 'Mes')).toBe('A cada 3 mês(es)')
    expect(descreverFrequencia(2, 'Semana')).toBe('A cada 2 semana(s)')
  })
})
