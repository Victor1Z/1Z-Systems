/**
 * Tipos do 1Z Finance — espelham o schema `finance.*`
 * ([[05 - Modelo de Dados]]) e os payloads da API.
 *
 * Convenções obrigatórias:
 * - Valores monetários chegam como **string** decimal (`"1500.00"`). D-014 proíbe
 *   ponto flutuante; no frontend isso significa não converter para `number` a não
 *   ser para formatar. Nenhum cálculo financeiro acontece aqui.
 * - Datas puras (competência, vencimento, liquidação) são `YYYY-MM-DD`.
 * - Carimbos de sistema (criação, atualização) são ISO completo.
 */

export type Decimal = string
export type DataIso = string

// ── Enums do domínio ────────────────────────────────────────────────────────

/** Transferência não é receita nem despesa (D-011); é um par de linhas (D-017). */
export type TipoTransacao = 'Receita' | 'Despesa' | 'TransferenciaSaida' | 'TransferenciaEntrada'

/** Os 6 status da máquina de estados fechada em D-019. `Ignorada` não existe. */
export type StatusTransacao =
  | 'Prevista'
  | 'Pendente'
  | 'Paga'
  | 'Recebida'
  | 'Atrasada'
  | 'Cancelada'

export type TipoConta =
  | 'ContaCorrente'
  | 'Poupanca'
  | 'DinheiroFisico'
  | 'CarteiraDigital'
  | 'Investimentos'
  | 'ContaConjunta'
  | 'Outros'

export type TipoCategoria = 'Receita' | 'Despesa'

export type FormaPagamento =
  | 'Dinheiro'
  | 'Debito'
  | 'Credito'
  | 'Pix'
  | 'Boleto'
  | 'TransferenciaBancaria'
  | 'Outros'

export type UnidadeFrequencia = 'Dia' | 'Semana' | 'Mes' | 'Ano'

export type TipoEncerramento = 'SemTermino' | 'AteData' | 'PorQuantidade'

/** Padrão: último dia do mês (D-013). */
export type RegraDiaInexistente = 'UltimoDiaDoMes' | 'PrimeiroDiaSeguinte' | 'Ignorar' | 'Manual'

export type RegraFimDeSemana = 'Manter' | 'Antecipar' | 'Adiar'

/** Escopo exigido em edição/exclusão de série recorrente (lacuna L-10 do contrato). */
export type EscopoRecorrencia = 'somenteEsta' | 'estaEProximas' | 'todaSerie'

// ── Entidades ───────────────────────────────────────────────────────────────

export interface Conta {
  id: string
  nome: string
  tipoConta: TipoConta
  instituicao: string | null
  saldoInicial: Decimal
  dataSaldoInicial: DataIso
  considerarNoPatrimonio: boolean
  ativa: boolean
}

/**
 * `SaldoAtual` nunca é campo persistido (D-018) — vem do endpoint de saldo,
 * sempre calculado. Saldo atual e saldo projetado são dois números diferentes
 * e não podem ser confundidos na interface.
 */
export interface SaldoConta {
  contaId: string
  saldoAtual: Decimal
  saldoProjetado: Decimal
  dataReferencia: DataIso
}

export interface Categoria {
  id: string
  categoriaPaiId: string | null
  nome: string
  tipoCategoria: TipoCategoria
  cor: string
  icone: string | null
  ativa: boolean
}

/** Categoria com os filhos aninhados, para exibição hierárquica. */
export interface CategoriaEmArvore extends Categoria {
  filhas: CategoriaEmArvore[]
}

/** A ocorrência financeira — entidade central do sistema (D-010). */
export interface Transacao {
  id: string
  contaId: string | null
  cartaoId: string | null
  categoriaId: string | null
  recorrenciaId: string | null
  parcelamentoId: string | null
  transferenciaId: string | null

  tipoTransacao: TipoTransacao
  descricao: string
  valorPrevisto: Decimal
  valorEfetivo: Decimal | null

  dataCompetencia: DataIso
  dataVencimento: DataIso
  dataLiquidacao: DataIso | null

  status: StatusTransacao
  formaPagamento: FormaPagamento | null

  essencial: boolean
  /** Dimensão independente de `essencial` — valor fixo ou estimado. */
  fixo: boolean
  entraNoOrcamento: boolean

  numeroParcela: number | null
  totalParcelas: number | null

  tags: string[]
  observacao: string | null

  dataCriacao: string
  dataAtualizacao: string | null

  /** Campos de leitura resolvidos pela API, para evitar N+1 na listagem. */
  contaNome: string | null
  categoriaNome: string | null
  categoriaCor: string | null
}

export interface Recorrencia {
  id: string
  contaId: string
  categoriaId: string | null
  formaPagamento: FormaPagamento | null
  tipoTransacao: Extract<TipoTransacao, 'Receita' | 'Despesa'>
  descricao: string
  valorPadrao: Decimal
  valorVariavel: boolean

  unidadeFrequencia: UnidadeFrequencia
  intervaloFrequencia: number

  dataInicio: DataIso
  tipoEncerramento: TipoEncerramento
  dataFim: DataIso | null
  quantidadeOcorrencias: number | null

  diaDoMes: number | null
  diaDaSemana: number | null
  regraDiaInexistente: RegraDiaInexistente
  regraFimDeSemana: RegraFimDeSemana
  /** Feriados nacionais entram no MVP (D-007). */
  considerarFeriados: boolean

  proximaExecucao: DataIso | null
  ativa: boolean

  /** Leitura: quantas ocorrências já foram geradas pelo job híbrido (D-003). */
  ocorrenciasGeradas: number
}

export interface Parcelamento {
  id: string
  descricao: string
  valorTotal: Decimal
  quantidadeParcelas: number
  dataPrimeiraParcela: DataIso
  intervaloMeses: number
  contaId: string | null
  cartaoId: string | null
  status: 'EmAndamento' | 'Concluido' | 'Cancelado'
  parcelasPagas: number
}

// ── Payloads de escrita ─────────────────────────────────────────────────────

export interface EntradaTransacao {
  tipoTransacao: TipoTransacao
  descricao: string
  valorPrevisto: Decimal
  /** Exatamente um entre `contaId` e `cartaoId` (CHECK constraint no banco). */
  contaId: string | null
  cartaoId: string | null
  categoriaId: string | null
  dataCompetencia: DataIso
  dataVencimento: DataIso
  formaPagamento: FormaPagamento | null
  essencial: boolean
  fixo: boolean
  entraNoOrcamento: boolean
  observacao: string | null
  tags: string[]
}

/** D-004: liquidação é sempre do valor total — não existe pagamento parcial. */
export interface EntradaLiquidacao {
  dataLiquidacao: DataIso
  valorEfetivo: Decimal
  formaPagamento: FormaPagamento | null
}

export interface EntradaTransferencia {
  contaOrigemId: string
  contaDestinoId: string
  valor: Decimal
  dataCompetencia: DataIso
  dataVencimento: DataIso
  descricao: string
  observacao: string | null
}

export interface EntradaConta {
  nome: string
  tipoConta: TipoConta
  instituicao: string | null
  saldoInicial: Decimal
  dataSaldoInicial: DataIso
  considerarNoPatrimonio: boolean
  ativa: boolean
}

export interface EntradaCategoria {
  nome: string
  tipoCategoria: TipoCategoria
  categoriaPaiId: string | null
  cor: string
  icone: string | null
  ativa: boolean
}

export interface EntradaRecorrencia {
  tipoTransacao: Extract<TipoTransacao, 'Receita' | 'Despesa'>
  descricao: string
  valorPadrao: Decimal
  valorVariavel: boolean
  contaId: string
  categoriaId: string | null
  formaPagamento: FormaPagamento | null
  unidadeFrequencia: UnidadeFrequencia
  intervaloFrequencia: number
  dataInicio: DataIso
  tipoEncerramento: TipoEncerramento
  dataFim: DataIso | null
  quantidadeOcorrencias: number | null
  regraDiaInexistente: RegraDiaInexistente
  regraFimDeSemana: RegraFimDeSemana
  considerarFeriados: boolean
}

// ── Filtros e consultas ─────────────────────────────────────────────────────

export interface FiltrosTransacao {
  dataInicio?: DataIso
  dataFim?: DataIso
  tipoTransacao?: TipoTransacao
  status?: StatusTransacao
  categoriaId?: string
  contaId?: string
  somenteRecorrentes?: boolean
  texto?: string
  pagina?: number
  tamanhoPagina?: number
}

// ── Dashboard ───────────────────────────────────────────────────────────────

export interface ResumoMensal {
  mesReferencia: string
  receitasPrevistas: Decimal
  receitasRealizadas: Decimal
  despesasPrevistas: Decimal
  despesasRealizadas: Decimal
  saldoRealizado: Decimal
  saldoProjetado: Decimal
  patrimonio: Decimal
  quantidadeAtrasadas: number
  valorAtrasado: Decimal
}

export interface PontoFluxoCaixa {
  data: DataIso
  entradas: Decimal
  saidas: Decimal
  saldoAcumulado: Decimal
  projetado: boolean
}

export interface GastoPorCategoria {
  categoriaId: string
  categoriaNome: string
  cor: string
  valor: Decimal
  participacao: number
}
