import { describe, expect, it } from 'vitest'
import {
  deslocarMesReferencia,
  formatarData,
  formatarMesReferencia,
  intervaloDoMes,
  paraDataLocal,
} from './datas'

describe('paraDataLocal', () => {
  it('interpreta data pura no fuso local, não em UTC', () => {
    // `new Date('2026-08-10')` daria 09/08 em fusos negativos — a causa clássica
    // de vencimento aparecendo um dia antes na tela.
    const data = paraDataLocal('2026-08-10')
    expect(data.getFullYear()).toBe(2026)
    expect(data.getMonth()).toBe(7)
    expect(data.getDate()).toBe(10)
  })
})

describe('formatarData', () => {
  it('formata no padrão brasileiro', () => {
    expect(formatarData('2026-08-10')).toBe('10/08/2026')
  })

  it('usa travessão para data ausente', () => {
    expect(formatarData(null)).toBe('—')
    expect(formatarData(undefined)).toBe('—')
  })
})

describe('mês de referência', () => {
  it('desloca respeitando a virada de ano', () => {
    expect(deslocarMesReferencia('2026-12', 1)).toBe('2027-01')
    expect(deslocarMesReferencia('2026-01', -1)).toBe('2025-12')
  })

  it('descreve o mês por extenso com inicial maiúscula', () => {
    expect(formatarMesReferencia('2026-08')).toBe('Agosto de 2026')
  })

  it('devolve o intervalo completo do mês', () => {
    expect(intervaloDoMes('2026-02')).toEqual({ inicio: '2026-02-01', fim: '2026-02-28' })
    // Ano bissexto: fevereiro tem 29 dias.
    expect(intervaloDoMes('2028-02').fim).toBe('2028-02-29')
  })
})
