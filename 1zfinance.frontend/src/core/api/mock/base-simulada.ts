import { addDays, endOfMonth, format, startOfMonth, subDays } from 'date-fns'
import type { ModuloUsuario } from '@/core/modules/modulos-api'
import type { UsuarioAutenticado } from '@/core/auth/tipos'
import { moduloFinance } from '@/modules/finance'
import type {
  Categoria,
  Conta,
  Recorrencia,
  Transacao,
} from '@/modules/finance/types'

/**
 * Base em memória usada quando `VITE_USAR_MOCK=true`.
 *
 * Existe porque o backend ainda não foi construído — permite desenvolver e
 * revisar as telas antes da Etapa 1. Não é fixture de teste e não deve virar
 * fonte de verdade: assim que a API subir, `VITE_USAR_MOCK=false` e este
 * arquivo some do caminho.
 *
 * As cores das categorias vêm da paleta categórica validada (ordem documentada),
 * o que mantém as fatias distinguíveis inclusive para daltonismo.
 */

const hoje = new Date()
const dia = (data: Date) => format(data, 'yyyy-MM-dd')

export const usuarioSimulado: UsuarioAutenticado = {
  id: '8f14e45f-ceea-467a-9f57-9c0e0b8d2f11',
  nome: 'Victor Both',
  email: 'victor@1zsystems.dev',
  fusoHorario: 'America/Sao_Paulo',
  idioma: 'pt-BR',
  status: 'Ativo',
  dataCriacao: '2026-08-02T12:00:00Z',
}

export const modulosSimulados: ModuloUsuario[] = [
  {
    id: 'm-finance',
    codigo: 'finance',
    nome: moduloFinance.nome,
    descricao: moduloFinance.descricao,
    versao: moduloFinance.versao,
    ativo: true,
    dataAtivacao: '2026-08-02T12:00:00Z',
  },
]

export const contasSimuladas: Conta[] = [
  {
    id: 'c1',
    nome: 'Conta corrente',
    tipoConta: 'ContaCorrente',
    instituicao: 'Banco do Brasil',
    saldoInicial: '4200.00',
    dataSaldoInicial: dia(startOfMonth(hoje)),
    considerarNoPatrimonio: true,
    ativa: true,
  },
  {
    id: 'c2',
    nome: 'Reserva de emergência',
    tipoConta: 'Investimentos',
    instituicao: 'Nubank',
    saldoInicial: '18500.00',
    dataSaldoInicial: dia(startOfMonth(hoje)),
    considerarNoPatrimonio: true,
    ativa: true,
  },
  {
    id: 'c3',
    nome: 'Carteira',
    tipoConta: 'DinheiroFisico',
    instituicao: null,
    saldoInicial: '260.00',
    dataSaldoInicial: dia(startOfMonth(hoje)),
    considerarNoPatrimonio: false,
    ativa: true,
  },
]

export const categoriasSimuladas: Categoria[] = [
  { id: 'k1', categoriaPaiId: null, nome: 'Moradia', tipoCategoria: 'Despesa', cor: '#2a78d6', icone: null, ativa: true },
  { id: 'k2', categoriaPaiId: null, nome: 'Alimentação', tipoCategoria: 'Despesa', cor: '#eb6834', icone: null, ativa: true },
  { id: 'k2a', categoriaPaiId: 'k2', nome: 'Supermercado', tipoCategoria: 'Despesa', cor: '#eb6834', icone: null, ativa: true },
  { id: 'k2b', categoriaPaiId: 'k2', nome: 'Restaurante', tipoCategoria: 'Despesa', cor: '#eb6834', icone: null, ativa: true },
  { id: 'k3', categoriaPaiId: null, nome: 'Transporte', tipoCategoria: 'Despesa', cor: '#1baf7a', icone: null, ativa: true },
  { id: 'k4', categoriaPaiId: null, nome: 'Saúde', tipoCategoria: 'Despesa', cor: '#eda100', icone: null, ativa: true },
  { id: 'k5', categoriaPaiId: null, nome: 'Lazer', tipoCategoria: 'Despesa', cor: '#e87ba4', icone: null, ativa: true },
  { id: 'k6', categoriaPaiId: null, nome: 'Assinaturas', tipoCategoria: 'Despesa', cor: '#008300', icone: null, ativa: true },
  { id: 'k7', categoriaPaiId: null, nome: 'Salário', tipoCategoria: 'Receita', cor: '#4a3aa7', icone: null, ativa: true },
  { id: 'k8', categoriaPaiId: null, nome: 'Freelance', tipoCategoria: 'Receita', cor: '#e34948', icone: null, ativa: true },
]

interface SementeTransacao {
  descricao: string
  tipo: 'Receita' | 'Despesa'
  valor: string
  categoriaId: string
  contaId: string
  deslocamentoDias: number
  status: Transacao['status']
  recorrente?: boolean
  parcela?: [number, number]
}

const sementes: SementeTransacao[] = [
  { descricao: 'Salário', tipo: 'Receita', valor: '7800.00', categoriaId: 'k7', contaId: 'c1', deslocamentoDias: -5, status: 'Recebida', recorrente: true },
  { descricao: 'Aluguel', tipo: 'Despesa', valor: '2100.00', categoriaId: 'k1', contaId: 'c1', deslocamentoDias: -4, status: 'Paga', recorrente: true },
  { descricao: 'Supermercado', tipo: 'Despesa', valor: '842.35', categoriaId: 'k2a', contaId: 'c1', deslocamentoDias: -3, status: 'Paga' },
  { descricao: 'Energia elétrica', tipo: 'Despesa', valor: '318.90', categoriaId: 'k1', contaId: 'c1', deslocamentoDias: -8, status: 'Atrasada', recorrente: true },
  { descricao: 'Combustível', tipo: 'Despesa', valor: '410.00', categoriaId: 'k3', contaId: 'c1', deslocamentoDias: -2, status: 'Paga' },
  { descricao: 'Plano de saúde', tipo: 'Despesa', valor: '689.00', categoriaId: 'k4', contaId: 'c1', deslocamentoDias: 3, status: 'Pendente', recorrente: true },
  { descricao: 'Streaming', tipo: 'Despesa', valor: '55.90', categoriaId: 'k6', contaId: 'c1', deslocamentoDias: 6, status: 'Prevista', recorrente: true },
  { descricao: 'Jantar fora', tipo: 'Despesa', valor: '186.40', categoriaId: 'k2b', contaId: 'c3', deslocamentoDias: -1, status: 'Paga' },
  { descricao: 'Notebook 3/10', tipo: 'Despesa', valor: '480.00', categoriaId: 'k5', contaId: 'c1', deslocamentoDias: 8, status: 'Prevista', parcela: [3, 10] },
  { descricao: 'Projeto freelance', tipo: 'Receita', valor: '2400.00', categoriaId: 'k8', contaId: 'c1', deslocamentoDias: 10, status: 'Pendente' },
  { descricao: 'Academia', tipo: 'Despesa', valor: '129.00', categoriaId: 'k4', contaId: 'c1', deslocamentoDias: 12, status: 'Prevista', recorrente: true },
  { descricao: 'Cinema', tipo: 'Despesa', valor: '94.00', categoriaId: 'k5', contaId: 'c3', deslocamentoDias: -6, status: 'Paga' },
]

export const transacoesSimuladas: Transacao[] = sementes.map((semente, indice) => {
  const vencimento = addDays(hoje, semente.deslocamentoDias)
  const liquidada = semente.status === 'Paga' || semente.status === 'Recebida'
  const categoria = categoriasSimuladas.find((item) => item.id === semente.categoriaId)
  const conta = contasSimuladas.find((item) => item.id === semente.contaId)

  return {
    id: `t${indice + 1}`,
    contaId: semente.contaId,
    cartaoId: null,
    categoriaId: semente.categoriaId,
    recorrenciaId: semente.recorrente ? `r${indice + 1}` : null,
    parcelamentoId: semente.parcela ? `p${indice + 1}` : null,
    transferenciaId: null,
    tipoTransacao: semente.tipo,
    descricao: semente.descricao,
    valorPrevisto: semente.valor,
    valorEfetivo: liquidada ? semente.valor : null,
    dataCompetencia: dia(startOfMonth(vencimento)),
    dataVencimento: dia(vencimento),
    dataLiquidacao: liquidada ? dia(vencimento) : null,
    status: semente.status,
    formaPagamento: semente.tipo === 'Receita' ? 'TransferenciaBancaria' : 'Debito',
    essencial: ['k1', 'k2a', 'k4'].includes(semente.categoriaId),
    fixo: Boolean(semente.recorrente),
    entraNoOrcamento: true,
    numeroParcela: semente.parcela?.[0] ?? null,
    totalParcelas: semente.parcela?.[1] ?? null,
    tags: [],
    observacao: null,
    dataCriacao: new Date().toISOString(),
    dataAtualizacao: null,
    contaNome: conta?.nome ?? null,
    categoriaNome: categoria?.nome ?? null,
    categoriaCor: categoria?.cor ?? null,
  }
})

export const recorrenciasSimuladas: Recorrencia[] = [
  {
    id: 'r1',
    contaId: 'c1',
    categoriaId: 'k7',
    formaPagamento: 'TransferenciaBancaria',
    tipoTransacao: 'Receita',
    descricao: 'Salário',
    valorPadrao: '7800.00',
    valorVariavel: false,
    unidadeFrequencia: 'Mes',
    intervaloFrequencia: 1,
    dataInicio: '2026-01-05',
    tipoEncerramento: 'SemTermino',
    dataFim: null,
    quantidadeOcorrencias: null,
    diaDoMes: 5,
    diaDaSemana: null,
    regraDiaInexistente: 'UltimoDiaDoMes',
    regraFimDeSemana: 'Antecipar',
    considerarFeriados: true,
    proximaExecucao: dia(addDays(endOfMonth(hoje), 5)),
    ativa: true,
    ocorrenciasGeradas: 8,
  },
  {
    id: 'r2',
    contaId: 'c1',
    categoriaId: 'k1',
    formaPagamento: 'Boleto',
    tipoTransacao: 'Despesa',
    descricao: 'Aluguel',
    valorPadrao: '2100.00',
    valorVariavel: false,
    unidadeFrequencia: 'Mes',
    intervaloFrequencia: 1,
    dataInicio: '2026-01-10',
    tipoEncerramento: 'SemTermino',
    dataFim: null,
    quantidadeOcorrencias: null,
    diaDoMes: 10,
    diaDaSemana: null,
    regraDiaInexistente: 'UltimoDiaDoMes',
    regraFimDeSemana: 'Manter',
    considerarFeriados: false,
    proximaExecucao: dia(addDays(endOfMonth(hoje), 10)),
    ativa: true,
    ocorrenciasGeradas: 8,
  },
  {
    id: 'r3',
    contaId: 'c1',
    categoriaId: 'k1',
    formaPagamento: 'Debito',
    tipoTransacao: 'Despesa',
    descricao: 'Energia elétrica',
    valorPadrao: '320.00',
    valorVariavel: true,
    unidadeFrequencia: 'Mes',
    intervaloFrequencia: 1,
    dataInicio: '2026-02-18',
    tipoEncerramento: 'SemTermino',
    dataFim: null,
    quantidadeOcorrencias: null,
    diaDoMes: 18,
    diaDaSemana: null,
    regraDiaInexistente: 'UltimoDiaDoMes',
    regraFimDeSemana: 'Adiar',
    considerarFeriados: true,
    proximaExecucao: dia(subDays(endOfMonth(hoje), 12)),
    ativa: true,
    ocorrenciasGeradas: 6,
  },
  {
    id: 'r4',
    contaId: 'c1',
    categoriaId: 'k6',
    formaPagamento: 'Credito',
    tipoTransacao: 'Despesa',
    descricao: 'Streaming',
    valorPadrao: '55.90',
    valorVariavel: false,
    unidadeFrequencia: 'Mes',
    intervaloFrequencia: 1,
    dataInicio: '2026-03-15',
    tipoEncerramento: 'PorQuantidade',
    dataFim: null,
    quantidadeOcorrencias: 12,
    diaDoMes: 15,
    diaDaSemana: null,
    regraDiaInexistente: 'UltimoDiaDoMes',
    regraFimDeSemana: 'Manter',
    considerarFeriados: false,
    proximaExecucao: dia(addDays(hoje, 6)),
    ativa: true,
    ocorrenciasGeradas: 5,
  },
]

export const permissoesSimuladas: string[] = moduloFinance.permissoes ?? []
