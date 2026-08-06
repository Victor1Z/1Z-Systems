import { describe, expect, it } from 'vitest'
import {
  formatarDinheiro,
  formatarDinheiroComSinal,
  mascararDinheiro,
  paraDecimalDaApi,
} from './dinheiro'

/**
 * Dinheiro é o ponto onde erro silencioso custa mais caro (D-014).
 * Estas conversões são a fronteira entre o que o usuário digita e o decimal
 * que vai para a API.
 */
describe('formatarDinheiro', () => {
  it('formata decimal em string no padrão brasileiro', () => {
    expect(formatarDinheiro('1500.00')).toBe('R$ 1.500,00')
  })

  it('trata nulo e vazio como zero, sem quebrar a tela', () => {
    expect(formatarDinheiro(null)).toBe('R$ 0,00')
    expect(formatarDinheiro('')).toBe('R$ 0,00')
    expect(formatarDinheiro(undefined)).toBe('R$ 0,00')
  })

  it('preserva os centavos', () => {
    expect(formatarDinheiro('842.35')).toBe('R$ 842,35')
    expect(formatarDinheiro('0.05')).toBe('R$ 0,05')
  })
})

describe('formatarDinheiroComSinal', () => {
  it('marca entrada e saída', () => {
    expect(formatarDinheiroComSinal('100.00', 'entrada')).toBe('+ R$ 100,00')
    expect(formatarDinheiroComSinal('100.00', 'saida')).toBe('− R$ 100,00')
  })

  it('não aplica sinal em transferência — não é receita nem despesa (D-011)', () => {
    expect(formatarDinheiroComSinal('100.00', 'neutro')).toBe('R$ 100,00')
  })
})

describe('paraDecimalDaApi', () => {
  it('converte o texto mascarado para decimal com ponto', () => {
    expect(paraDecimalDaApi('1.500,00')).toBe('1500.00')
    expect(paraDecimalDaApi('R$ 2.100,50')).toBe('2100.50')
    expect(paraDecimalDaApi('42,90')).toBe('42.90')
  })

  it('devolve zero para entrada inválida em vez de NaN', () => {
    expect(paraDecimalDaApi('abc')).toBe('0.00')
    expect(paraDecimalDaApi('')).toBe('0.00')
  })
})

describe('mascararDinheiro', () => {
  it('constrói o valor da direita para a esquerda, como caixa registradora', () => {
    expect(mascararDinheiro('5')).toBe('0,05')
    expect(mascararDinheiro('50')).toBe('0,50')
    expect(mascararDinheiro('123456')).toBe('1.234,56')
  })

  it('ignora caracteres não numéricos', () => {
    expect(mascararDinheiro('R$ 1a2b3')).toBe('1,23')
  })

  it('mantém o campo vazio quando não há dígito', () => {
    expect(mascararDinheiro('')).toBe('')
    expect(mascararDinheiro('abc')).toBe('')
  })
})
