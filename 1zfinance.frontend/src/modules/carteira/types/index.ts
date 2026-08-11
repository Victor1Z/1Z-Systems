/**
 * Tipos do 1Z Carteira — espelham o schema `carteira.*` e os payloads da API.
 *
 * Convenções obrigatórias, as mesmas do 1Z Finance:
 * - Valores monetários chegam como **string** decimal (`"1500.00"`). D-014 proíbe
 *   ponto flutuante; aqui isso significa não converter para `number` a não ser
 *   para formatar. Nenhum cálculo financeiro acontece no frontend — preço médio,
 *   rentabilidade e percentual da carteira vêm prontos do backend.
 * - Datas puras são `YYYY-MM-DD`; carimbos de sistema são ISO completo.
 */

export type Decimal = string
export type DataIso = string

// ── Enums do domínio ────────────────────────────────────────────────────────

/**
 * Classe do ativo. É por este eixo que a meta de alocação e o indicador
 * "Comprar?" operam (C-04) — a meta é por classe, não por papel.
 *
 * Nesta entrega só `Acao`, `Fii` e `Etf` têm fonte de preço (C-01). As demais
 * aceitam lançamento e cálculo de custo, mas ficam sem preço atual.
 */
export type TipoAtivo = 'Acao' | 'Fii' | 'Etf' | 'Cripto' | 'RendaFixa' | 'Outro'

/** Eventos societários (desdobramento, grupamento) ficam fora desta entrega. */
export type TipoMovimentacao = 'Compra' | 'Venda' | 'Provento'

// ── Entidades ───────────────────────────────────────────────────────────────

export interface Carteira {
  id: string
  nome: string
  descricao: string | null
  ativa: boolean
  /** Resolvida no backend a partir de `core.preferencia_usuario` (C-06), não do navegador. */
  selecionada: boolean
}

export interface Ativo {
  id: string
  codigo: string
  tipoAtivo: TipoAtivo
  nome: string | null
}

/**
 * Posição consolidada de um papel — tudo derivado das movimentações.
 *
 * Os campos de preço são **anuláveis**: a fonte externa pode estar fora do ar,
 * sem token, ou não cobrir aquela classe nesta entrega. Quando vierem nulos, a
 * tela mostra "—" em vez de zero, que seria mentira.
 */
export interface Posicao {
  ativoId: string
  codigo: string
  tipoAtivo: TipoAtivo
  nome: string | null
  /** String com até 8 casas — cripto se compra em fração. Não é dinheiro. */
  quantidade: Decimal
  precoMedio: Decimal
  custoTotal: Decimal
  /** Tudo o que já foi comprado, inclusive o que já foi vendido. Base da rentabilidade. */
  totalInvestido: Decimal
  resultadoRealizado: Decimal
  proventosRecebidos: Decimal
  precoAtual: Decimal | null
  saldoAtual: Decimal | null
  variacao: Decimal | null
  variacaoPercentual: Decimal | null
  rentabilidade: Decimal | null
  percentualDaCarteira: Decimal | null
  cotacaoAtualizadaEm: string | null
}

/** Participação real × meta, por classe de ativo. Origem do indicador "Comprar?". */
export interface Alocacao {
  tipoAtivo: TipoAtivo
  saldoAtual: Decimal
  percentualAtual: Decimal | null
  percentualIdeal: Decimal | null
  comprar: boolean
  valorParaAtingirMeta: Decimal | null
}

export interface Movimentacao {
  id: string
  carteiraId: string
  ativoId: string
  codigo: string
  tipoAtivo: TipoAtivo
  tipo: TipoMovimentacao
  data: DataIso
  quantidade: Decimal
  precoUnitario: Decimal
  outrosCustos: Decimal
  valorBruto: Decimal
  valorLiquido: Decimal
  observacao: string | null
}

/**
 * Ponto da curva de evolução — **custo investido**, não patrimônio a mercado (C-03).
 * Responde "quanto eu já coloquei nisso", não "quanto isso valia naquele dia".
 */
export interface PontoDeEvolucao {
  data: DataIso
  custoAcumulado: Decimal
}

export interface ResumoDaCarteira {
  carteiraId: string
  nome: string
  patrimonioAtual: Decimal | null
  custoTotal: Decimal
  totalInvestido: Decimal
  resultadoRealizado: Decimal
  proventosRecebidos: Decimal
  rentabilidade: Decimal | null
  quantidadeDeAtivos: number
  /** Quantos papéis ficaram sem preço. A tela avisa em vez de silenciar. */
  cotacoesIndisponiveis: number
  posicoes: Posicao[]
  alocacoes: Alocacao[]
}

/** Preço sugerido na tela de lançamento. `preco: null` é resposta normal, não erro. */
export interface Cotacao {
  codigo: string
  nome: string | null
  preco: Decimal | null
  variacaoPercentualNoDia: Decimal | null
  atualizadoEm: string | null
}

export interface MetaDaClasse {
  tipoAtivo: TipoAtivo
  percentualIdeal: Decimal
}

// ── Payloads de escrita ─────────────────────────────────────────────────────

export interface EntradaCarteira {
  nome: string
  descricao: string | null
  ativa: boolean
}

/**
 * Uma compra ou venda. O ativo é identificado por **código e tipo**, não por id:
 * quem lança digita "PETR4", e o papel é criado na carteira se ainda não existir.
 */
export interface EntradaNegocio {
  codigo: string
  tipoAtivo: TipoAtivo
  tipo: Extract<TipoMovimentacao, 'Compra' | 'Venda'>
  data: DataIso
  quantidade: Decimal
  precoUnitario: Decimal
  outrosCustos: Decimal
  observacao: string | null
}

export interface EntradaProvento {
  codigo: string
  tipoAtivo: TipoAtivo
  data: DataIso
  valor: Decimal
  observacao: string | null
}

/** Correção de lançamento. Tipo e ativo não mudam — para isso, exclua e lance de novo. */
export interface EntradaCorrecaoMovimentacao {
  data: DataIso
  quantidade: Decimal
  precoUnitario: Decimal
  outrosCustos: Decimal
  observacao: string | null
}

export interface EntradaAtivo {
  tipoAtivo: TipoAtivo
  nome: string | null
}

/** A lista enviada **substitui** a alocação inteira da carteira. */
export interface EntradaAlocacao {
  metas: MetaDaClasse[]
}

export interface FiltrosMovimentacao {
  carteiraId?: string
  ativoId?: string
  tipoAtivo?: TipoAtivo
  tipo?: TipoMovimentacao
  dataInicio?: string
  dataFim?: string
  texto?: string
  pagina?: number
  tamanhoPagina?: number
}

/** Recorte de período do dashboard — os mesmos atalhos que a especificação pede. */
export type PeriodoDoDashboard = 'hoje' | '7d' | '30d' | '6m' | '1a' | 'tudo' | 'personalizado'
