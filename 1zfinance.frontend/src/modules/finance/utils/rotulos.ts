import type {
  ClassificacaoImportacao,
  FormaPagamento,
  RegraDiaInexistente,
  RegraFimDeSemana,
  SituacaoItemImportacao,
  StatusImportacao,
  StatusTransacao,
  TipoConta,
  TipoCorrespondencia,
  TipoEncerramento,
  TipoTransacao,
  UnidadeFrequencia,
} from '../types'

/** Rótulos de exibição. Os valores crus são os do backend (D-006, português). */

export const ROTULO_TIPO_TRANSACAO: Record<TipoTransacao, string> = {
  Receita: 'Receita',
  Despesa: 'Despesa',
  TransferenciaSaida: 'Transferência (saída)',
  TransferenciaEntrada: 'Transferência (entrada)',
}

export const ROTULO_STATUS: Record<StatusTransacao, string> = {
  Prevista: 'Prevista',
  Pendente: 'Pendente',
  Paga: 'Paga',
  Recebida: 'Recebida',
  Atrasada: 'Atrasada',
  Cancelada: 'Cancelada',
}

export const ROTULO_TIPO_CONTA: Record<TipoConta, string> = {
  ContaCorrente: 'Conta corrente',
  Poupanca: 'Poupança',
  DinheiroFisico: 'Dinheiro físico',
  CarteiraDigital: 'Carteira digital',
  Investimentos: 'Investimentos',
  ContaConjunta: 'Conta conjunta',
  Outros: 'Outros',
}

export const ROTULO_FORMA_PAGAMENTO: Record<FormaPagamento, string> = {
  Dinheiro: 'Dinheiro',
  Debito: 'Débito',
  Credito: 'Crédito',
  Pix: 'Pix',
  Boleto: 'Boleto',
  TransferenciaBancaria: 'Transferência bancária',
  Outros: 'Outros',
}

export const ROTULO_UNIDADE_FREQUENCIA: Record<UnidadeFrequencia, string> = {
  Dia: 'dia(s)',
  Semana: 'semana(s)',
  Mes: 'mês(es)',
  Ano: 'ano(s)',
}

export const ROTULO_TIPO_ENCERRAMENTO: Record<TipoEncerramento, string> = {
  SemTermino: 'Sem término',
  AteData: 'Até uma data',
  PorQuantidade: 'Por quantidade de ocorrências',
}

export const ROTULO_REGRA_DIA_INEXISTENTE: Record<RegraDiaInexistente, string> = {
  UltimoDiaDoMes: 'Usar o último dia do mês',
  PrimeiroDiaSeguinte: 'Usar o primeiro dia do mês seguinte',
  Ignorar: 'Não gerar a ocorrência',
  Manual: 'Perguntar a cada ocorrência',
}

export const ROTULO_REGRA_FIM_DE_SEMANA: Record<RegraFimDeSemana, string> = {
  Manter: 'Manter no fim de semana',
  Antecipar: 'Antecipar para o dia útil anterior',
  Adiar: 'Adiar para o próximo dia útil',
}

export const ROTULO_CLASSIFICACAO_IMPORTACAO: Record<ClassificacaoImportacao, string> = {
  Despesa: 'Despesa',
  Receita: 'Receita',
  TransferenciaInterna: 'Transferência entre contas',
}

export const ROTULO_TIPO_CORRESPONDENCIA: Record<TipoCorrespondencia, string> = {
  Contem: 'Contém o trecho',
  Prefixo: 'Começa com o trecho',
  Exato: 'É exatamente o trecho',
}

export const ROTULO_STATUS_IMPORTACAO: Record<StatusImportacao, string> = {
  Pendente: 'Aguardando confirmação',
  Confirmado: 'Importado',
  Descartado: 'Descartado',
}

export const ROTULO_SITUACAO_ITEM: Record<SituacaoItemImportacao, string> = {
  Pronto: 'Pronto',
  Duplicado: 'Já importado',
  RequerContaDestino: 'Falta a outra conta',
  Importado: 'Importado',
  Ignorado: 'Fora do lote',
}

/**
 * Classificações que uma linha aceita, dada a direção do dinheiro no extrato.
 *
 * A direção é fato do banco e não se altera: um débito nunca vira receita. O
 * que o usuário decide é a **natureza** — se aquela saída é despesa ou
 * transferência para outra conta dele.
 */
export function classificacoesPossiveis(ehCredito: boolean): ClassificacaoImportacao[] {
  return [ehCredito ? 'Receita' : 'Despesa', 'TransferenciaInterna']
}

/** Só o que está `Pronto` vira transação — o resto fica de fora do lote. */
export function itemEntraNaImportacao(situacao: SituacaoItemImportacao): boolean {
  return situacao === 'Pronto'
}

/** Converte um `Record` de rótulos em opções para `<CampoSelecao>`. */
export function paraOpcoes<T extends string>(rotulos: Record<T, string>) {
  return (Object.entries(rotulos) as [T, string][]).map(([valor, rotulo]) => ({ valor, rotulo }))
}

/** Descrição legível da frequência: `A cada 2 mês(es)`. */
export function descreverFrequencia(intervalo: number, unidade: UnidadeFrequencia): string {
  if (intervalo === 1) {
    const singulares: Record<UnidadeFrequencia, string> = {
      Dia: 'Diária',
      Semana: 'Semanal',
      Mes: 'Mensal',
      Ano: 'Anual',
    }
    return singulares[unidade]
  }
  return `A cada ${intervalo} ${ROTULO_UNIDADE_FREQUENCIA[unidade]}`
}

/** Movimento do dinheiro para efeito de sinal e cor. Transferência é neutra (D-011). */
export function movimentoDoTipo(tipo: TipoTransacao): 'entrada' | 'saida' | 'neutro' {
  if (tipo === 'Receita') return 'entrada'
  if (tipo === 'Despesa') return 'saida'
  return 'neutro'
}

/**
 * Ação de liquidação conforme o tipo — despesa vira `Paga`, receita vira
 * `Recebida` (D-019). O endpoint é o mesmo (`/liquidar`), só o rótulo muda.
 */
export function rotuloLiquidacao(tipo: TipoTransacao): string {
  return tipo === 'Receita' ? 'Marcar como recebida' : 'Marcar como paga'
}

/** Status que ainda aceitam liquidação. */
export function podeLiquidar(status: StatusTransacao): boolean {
  return status === 'Pendente' || status === 'Atrasada'
}

/** `Paga`/`Recebida` voltam para `Pendente` por estorno (D-019). */
export function podeEstornar(status: StatusTransacao): boolean {
  return status === 'Paga' || status === 'Recebida'
}

export function podeCancelar(status: StatusTransacao): boolean {
  return status !== 'Cancelada'
}
