import type { TipoAtivo, TipoMovimentacao } from '../types'

export const ROTULO_TIPO_ATIVO: Record<TipoAtivo, string> = {
  Acao: 'Ação',
  Fii: 'FII',
  Etf: 'ETF',
  Cripto: 'Criptomoeda',
  RendaFixa: 'Renda fixa',
  Outro: 'Outro',
}

export const ROTULO_TIPO_MOVIMENTACAO: Record<TipoMovimentacao, string> = {
  Compra: 'Compra',
  Venda: 'Venda',
  Provento: 'Provento',
}

export const TIPOS_DE_ATIVO: TipoAtivo[] = ['Acao', 'Fii', 'Etf', 'Cripto', 'RendaFixa', 'Outro']

/**
 * Classes que têm fonte de preço nesta entrega (C-01). As demais aceitam
 * lançamento e cálculo de custo, mas ficam sem preço atual — e a tela precisa
 * dizer isso ao usuário antes de ele estranhar o patrimônio incompleto.
 */
export const TIPOS_COM_COTACAO: TipoAtivo[] = ['Acao', 'Fii', 'Etf']

export function temCotacao(tipoAtivo: TipoAtivo): boolean {
  return TIPOS_COM_COTACAO.includes(tipoAtivo)
}

export const OPCOES_TIPO_ATIVO = TIPOS_DE_ATIVO.map((tipo) => ({
  valor: tipo,
  rotulo: ROTULO_TIPO_ATIVO[tipo],
}))
