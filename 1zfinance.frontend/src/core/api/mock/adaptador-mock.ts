import type { AxiosAdapter, AxiosResponse, InternalAxiosRequestConfig } from 'axios'
import { eachDayOfInterval, endOfMonth, format, parseISO, startOfMonth } from 'date-fns'
import { axiosInstance } from '@/core/api/cliente-http'
import type { ProblemDetails } from '@/core/api/tipos'
import {
  categoriasSimuladas,
  contasSimuladas,
  modulosSimulados,
  permissoesSimuladas,
  recorrenciasSimuladas,
  transacoesSimuladas,
  usuarioSimulado,
} from './base-simulada'
import type {
  Categoria,
  Conta,
  FiltrosTransacao,
  GastoPorCategoria,
  PontoFluxoCaixa,
  Recorrencia,
  ResumoMensal,
  Transacao,
} from '@/modules/finance/types'

/**
 * Adaptador que responde às requisições sem rede, para desenvolver as telas
 * antes de o backend existir. Ligado por `VITE_USAR_MOCK=true`.
 *
 * Cálculos aqui são simplificações deliberadas — no produto real saldo, fluxo
 * projetado e geração de recorrência são responsabilidade do backend.
 */

const estado = {
  autenticado: false,
  modulos: [...modulosSimulados],
  contas: [...contasSimuladas],
  categorias: [...categoriasSimuladas],
  transacoes: [...transacoesSimuladas],
  recorrencias: [...recorrenciasSimuladas],
}

const ATRASO_MS = 220

type Manipulador = (contexto: Contexto) => unknown

interface Contexto {
  parametros: Record<string, string>
  consulta: Record<string, string>
  corpo: Record<string, unknown>
}

interface Rota {
  metodo: string
  padrao: string
  manipulador: Manipulador
}

const rotas: Rota[] = [
  // ── Núcleo ───────────────────────────────────────────────────────────────
  {
    metodo: 'POST',
    padrao: '/core/sessao',
    manipulador: () => {
      estado.autenticado = true
      return sessao()
    },
  },
  {
    metodo: 'POST',
    padrao: '/core/sessao/renovar',
    manipulador: () => {
      // Sem cookie de refresh de verdade, a sessão simulada não sobrevive a um
      // recarregamento — o app cai na tela de login, que é o comportamento certo.
      if (!estado.autenticado) {
        throw problema(401, 'unauthorized', 'Sessão não encontrada.')
      }
      return sessao()
    },
  },
  {
    metodo: 'DELETE',
    padrao: '/core/sessao',
    manipulador: () => {
      estado.autenticado = false
      return undefined
    },
  },
  {
    metodo: 'POST',
    padrao: '/core/usuarios',
    manipulador: () => {
      estado.autenticado = true
      return sessao()
    },
  },
  { metodo: 'GET', padrao: '/core/usuarios/eu', manipulador: () => usuarioSimulado },
  { metodo: 'POST', padrao: '/core/senha/recuperacao', manipulador: () => undefined },
  { metodo: 'GET', padrao: '/core/permissoes', manipulador: () => permissoesSimuladas },
  { metodo: 'GET', padrao: '/core/modulos', manipulador: () => estado.modulos },
  {
    metodo: 'PUT',
    padrao: '/core/modulos/:codigo',
    manipulador: ({ parametros, corpo }) => {
      const modulo = estado.modulos.find((item) => item.codigo === parametros.codigo)
      if (!modulo) throw problema(404, 'resource_not_found', 'Módulo não encontrado.')
      modulo.ativo = Boolean(corpo.ativo)
      return modulo
    },
  },

  // ── Contas ───────────────────────────────────────────────────────────────
  { metodo: 'GET', padrao: '/finance/contas', manipulador: () => estado.contas },
  {
    metodo: 'POST',
    padrao: '/finance/contas',
    manipulador: ({ corpo }) => {
      const conta = { id: novoId('c'), ...(corpo as unknown as Conta) }
      estado.contas.push(conta)
      return conta
    },
  },
  {
    metodo: 'PUT',
    padrao: '/finance/contas/:id',
    manipulador: ({ parametros, corpo }) => {
      const indice = estado.contas.findIndex((conta) => conta.id === parametros.id)
      if (indice === -1) throw problema(404, 'resource_not_found', 'Conta não encontrada.')
      estado.contas[indice] = { ...estado.contas[indice], ...(corpo as unknown as Conta) }
      return estado.contas[indice]
    },
  },
  {
    metodo: 'GET',
    padrao: '/finance/contas/:id/saldo',
    manipulador: ({ parametros }) => calcularSaldo(parametros.id),
  },

  // ── Categorias ───────────────────────────────────────────────────────────
  { metodo: 'GET', padrao: '/finance/categorias', manipulador: () => estado.categorias },
  {
    metodo: 'POST',
    padrao: '/finance/categorias',
    manipulador: ({ corpo }) => {
      const categoria = { id: novoId('k'), ...(corpo as unknown as Categoria) }
      estado.categorias.push(categoria)
      return categoria
    },
  },

  // ── Transações ───────────────────────────────────────────────────────────
  {
    metodo: 'GET',
    padrao: '/finance/transacoes',
    manipulador: ({ consulta }) => listarTransacoes(consulta as unknown as FiltrosTransacao),
  },
  {
    metodo: 'POST',
    padrao: '/finance/transacoes',
    manipulador: ({ corpo }) => {
      const transacao = montarTransacao(corpo)
      estado.transacoes.unshift(transacao)
      return transacao
    },
  },
  {
    metodo: 'PUT',
    padrao: '/finance/transacoes/:id',
    manipulador: ({ parametros, corpo }) => {
      const transacao = acharTransacao(parametros.id)
      Object.assign(transacao, corpo, {
        ...enriquecer(corpo),
        dataAtualizacao: new Date().toISOString(),
      })
      return transacao
    },
  },
  {
    metodo: 'POST',
    padrao: '/finance/transacoes/:id/liquidar',
    manipulador: ({ parametros, corpo }) => {
      const transacao = acharTransacao(parametros.id)
      // Despesa vira Paga, receita vira Recebida — mesma ação, status distinto.
      transacao.status = transacao.tipoTransacao === 'Receita' ? 'Recebida' : 'Paga'
      transacao.dataLiquidacao = String(corpo.dataLiquidacao)
      transacao.valorEfetivo = String(corpo.valorEfetivo)
      return transacao
    },
  },
  {
    metodo: 'POST',
    padrao: '/finance/transacoes/:id/estornar',
    manipulador: ({ parametros }) => {
      const transacao = acharTransacao(parametros.id)
      transacao.status = 'Pendente'
      transacao.dataLiquidacao = null
      transacao.valorEfetivo = null
      return transacao
    },
  },
  {
    metodo: 'POST',
    padrao: '/finance/transacoes/:id/cancelar',
    manipulador: ({ parametros }) => {
      const transacao = acharTransacao(parametros.id)
      transacao.status = 'Cancelada'
      return transacao
    },
  },
  {
    metodo: 'POST',
    padrao: '/finance/transacoes/:id/reabrir',
    manipulador: ({ parametros }) => {
      const transacao = acharTransacao(parametros.id)
      transacao.status = 'Pendente'
      return transacao
    },
  },
  {
    metodo: 'DELETE',
    padrao: '/finance/transacoes/:id',
    manipulador: ({ parametros }) => {
      // Exclusão lógica (D-015): some da listagem, permanece na base.
      estado.transacoes = estado.transacoes.filter(
        (transacao) => transacao.id !== parametros.id,
      )
      return undefined
    },
  },

  // ── Recorrências ─────────────────────────────────────────────────────────
  { metodo: 'GET', padrao: '/finance/recorrencias', manipulador: () => estado.recorrencias },
  {
    metodo: 'POST',
    padrao: '/finance/recorrencias',
    manipulador: ({ corpo }) => {
      const recorrencia = {
        id: novoId('r'),
        diaDoMes: null,
        diaDaSemana: null,
        proximaExecucao: String(corpo.dataInicio),
        ativa: true,
        ocorrenciasGeradas: 0,
        ...(corpo as unknown as Recorrencia),
      }
      estado.recorrencias.push(recorrencia)
      return recorrencia
    },
  },
  {
    metodo: 'PUT',
    padrao: '/finance/recorrencias/:id',
    manipulador: ({ parametros, corpo }) => {
      const recorrencia = acharRecorrencia(parametros.id)
      Object.assign(recorrencia, corpo)
      return recorrencia
    },
  },
  {
    metodo: 'POST',
    padrao: '/finance/recorrencias/:id/encerrar',
    manipulador: ({ parametros }) => {
      const recorrencia = acharRecorrencia(parametros.id)
      recorrencia.ativa = false
      return recorrencia
    },
  },
  {
    metodo: 'POST',
    padrao: '/finance/recorrencias/:id/gerar-ocorrencias',
    manipulador: ({ parametros }) => {
      const recorrencia = acharRecorrencia(parametros.id)
      // Idempotência do job (regra de integridade nº 5): já gerado não regera.
      const faltantes = Math.max(0, 12 - recorrencia.ocorrenciasGeradas)
      recorrencia.ocorrenciasGeradas += faltantes
      return { geradas: faltantes }
    },
  },

  // ── Dashboard ────────────────────────────────────────────────────────────
  {
    metodo: 'GET',
    padrao: '/finance/dashboard/resumo',
    manipulador: ({ consulta }) => calcularResumo(consulta.mesReferencia),
  },
  {
    metodo: 'GET',
    padrao: '/finance/dashboard/fluxo-caixa',
    manipulador: ({ consulta }) => calcularFluxo(consulta.mesReferencia),
  },
  {
    metodo: 'GET',
    padrao: '/finance/dashboard/gastos-por-categoria',
    manipulador: ({ consulta }) => calcularGastos(consulta.mesReferencia),
  },
]

// ── Infraestrutura do adaptador ────────────────────────────────────────────

export function instalarAdaptadorMock(): void {
  const adaptador: AxiosAdapter = async (config) => {
    await new Promise((resolver) => setTimeout(resolver, ATRASO_MS))

    const metodo = (config.method ?? 'get').toUpperCase()
    const caminho = (config.url ?? '').split('?')[0]

    for (const rota of rotas) {
      if (rota.metodo !== metodo) continue

      const parametros = casar(rota.padrao, caminho)
      if (!parametros) continue

      try {
        const resultado = rota.manipulador({
          parametros,
          consulta: normalizarConsulta(config.params),
          corpo: interpretarCorpo(config.data),
        })
        return resposta(config, 200, { data: resultado })
      } catch (erro) {
        const detalhe = erro as ProblemDetails
        throw Object.assign(new Error(detalhe.title), {
          isAxiosError: true,
          config,
          response: resposta(config, detalhe.status, detalhe),
        })
      }
    }

    const naoEncontrado = problema(404, 'resource_not_found', `Sem mock para ${metodo} ${caminho}`)
    throw Object.assign(new Error(naoEncontrado.title), {
      isAxiosError: true,
      config,
      response: resposta(config, 404, naoEncontrado),
    })
  }

  axiosInstance.defaults.adapter = adaptador
}

/** `/finance/contas/:id/saldo` × `/finance/contas/c1/saldo`. */
function casar(padrao: string, caminho: string): Record<string, string> | null {
  const partesPadrao = padrao.split('/')
  const partesCaminho = caminho.split('/')
  if (partesPadrao.length !== partesCaminho.length) return null

  const parametros: Record<string, string> = {}
  for (let indice = 0; indice < partesPadrao.length; indice += 1) {
    const esperado = partesPadrao[indice]
    const recebido = partesCaminho[indice]
    if (esperado.startsWith(':')) {
      parametros[esperado.slice(1)] = recebido
    } else if (esperado !== recebido) {
      return null
    }
  }
  return parametros
}

function resposta(
  config: InternalAxiosRequestConfig,
  status: number,
  data: unknown,
): AxiosResponse {
  return { data, status, statusText: '', headers: {}, config }
}

function problema(status: number, type: string, title: string): ProblemDetails {
  return { status, type, title }
}

function interpretarCorpo(dados: unknown): Contexto['corpo'] {
  if (typeof dados !== 'string' || dados === '') return {} as Contexto['corpo']
  try {
    return JSON.parse(dados)
  } catch {
    return {} as Contexto['corpo']
  }
}

function normalizarConsulta(params: unknown): Record<string, string> {
  if (!params || typeof params !== 'object') return {}
  return Object.fromEntries(
    Object.entries(params as Record<string, unknown>)
      .filter(([, valor]) => valor !== undefined && valor !== null && valor !== '')
      .map(([chave, valor]) => [chave, String(valor)]),
  )
}

let contador = 100
function novoId(prefixo: string): string {
  contador += 1
  return `${prefixo}${contador}`
}

function sessao() {
  return { accessToken: 'token-simulado', expiraEm: 900, usuario: usuarioSimulado }
}

function acharTransacao(id: string): Transacao {
  const transacao = estado.transacoes.find((item) => item.id === id)
  if (!transacao) throw problema(404, 'resource_not_found', 'Transação não encontrada.')
  return transacao
}

function acharRecorrencia(id: string): Recorrencia {
  const recorrencia = estado.recorrencias.find((item) => item.id === id)
  if (!recorrencia) throw problema(404, 'resource_not_found', 'Recorrência não encontrada.')
  return recorrencia
}

function enriquecer(corpo: Record<string, unknown>) {
  const conta = estado.contas.find((item) => item.id === corpo.contaId)
  const categoria = estado.categorias.find((item) => item.id === corpo.categoriaId)
  return {
    contaNome: conta?.nome ?? null,
    categoriaNome: categoria?.nome ?? null,
    categoriaCor: categoria?.cor ?? null,
  }
}

function montarTransacao(corpo: Record<string, unknown>): Transacao {
  return {
    id: novoId('t'),
    recorrenciaId: null,
    parcelamentoId: null,
    transferenciaId: null,
    valorEfetivo: null,
    dataLiquidacao: null,
    status: 'Pendente',
    numeroParcela: null,
    totalParcelas: null,
    dataCriacao: new Date().toISOString(),
    dataAtualizacao: null,
    ...(corpo as unknown as Transacao),
    ...enriquecer(corpo),
  }
}

function listarTransacoes(filtros: FiltrosTransacao) {
  const texto = (filtros.texto ?? '').toLowerCase()

  const filtradas = estado.transacoes.filter((transacao) => {
    if (filtros.dataInicio && transacao.dataVencimento < filtros.dataInicio) return false
    if (filtros.dataFim && transacao.dataVencimento > filtros.dataFim) return false
    if (filtros.tipoTransacao && transacao.tipoTransacao !== filtros.tipoTransacao) return false
    if (filtros.status && transacao.status !== filtros.status) return false
    if (filtros.contaId && transacao.contaId !== filtros.contaId) return false
    if (filtros.categoriaId && transacao.categoriaId !== filtros.categoriaId) return false
    if (texto && !transacao.descricao.toLowerCase().includes(texto)) return false
    return true
  })

  filtradas.sort((a, b) => a.dataVencimento.localeCompare(b.dataVencimento))

  const pagina = Number(filtros.pagina ?? 1)
  const tamanhoPagina = Number(filtros.tamanhoPagina ?? 25)
  const inicio = (pagina - 1) * tamanhoPagina

  return {
    itens: filtradas.slice(inicio, inicio + tamanhoPagina),
    pagina,
    tamanhoPagina,
    total: filtradas.length,
    totalPaginas: Math.max(1, Math.ceil(filtradas.length / tamanhoPagina)),
  }
}

const liquidados = new Set(['Paga', 'Recebida'])

function calcularSaldo(contaId: string) {
  const conta = estado.contas.find((item) => item.id === contaId)
  if (!conta) throw problema(404, 'resource_not_found', 'Conta não encontrada.')

  const daConta = estado.transacoes.filter((transacao) => transacao.contaId === contaId)

  const somar = (apenasLiquidados: boolean) =>
    daConta.reduce((total, transacao) => {
      if (transacao.status === 'Cancelada') return total
      if (apenasLiquidados && !liquidados.has(transacao.status)) return total
      const valor = Number(transacao.valorEfetivo ?? transacao.valorPrevisto)
      return transacao.tipoTransacao === 'Receita' ? total + valor : total - valor
    }, Number(conta.saldoInicial))

  return {
    contaId,
    // Previsto não entra no saldo atual — só no projetado.
    saldoAtual: somar(true).toFixed(2),
    saldoProjetado: somar(false).toFixed(2),
    dataReferencia: format(new Date(), 'yyyy-MM-dd'),
  }
}

function doMes(mesReferencia: string) {
  const inicio = format(startOfMonth(parseISO(`${mesReferencia}-01`)), 'yyyy-MM-dd')
  const fim = format(endOfMonth(parseISO(`${mesReferencia}-01`)), 'yyyy-MM-dd')
  return estado.transacoes.filter(
    (transacao) =>
      transacao.status !== 'Cancelada' &&
      transacao.dataVencimento >= inicio &&
      transacao.dataVencimento <= fim,
  )
}

function calcularResumo(mesReferencia: string): ResumoMensal {
  const transacoes = doMes(mesReferencia)

  const somar = (tipo: 'Receita' | 'Despesa', apenasLiquidados: boolean) =>
    transacoes
      .filter(
        (transacao) =>
          transacao.tipoTransacao === tipo &&
          (!apenasLiquidados || liquidados.has(transacao.status)),
      )
      .reduce(
        (total, transacao) => total + Number(transacao.valorEfetivo ?? transacao.valorPrevisto),
        0,
      )

  const atrasadas = transacoes.filter((transacao) => transacao.status === 'Atrasada')

  const receitasRealizadas = somar('Receita', true)
  const despesasRealizadas = somar('Despesa', true)
  const receitasPrevistas = somar('Receita', false)
  const despesasPrevistas = somar('Despesa', false)

  const patrimonio = estado.contas
    .filter((conta) => conta.considerarNoPatrimonio)
    .reduce((total, conta) => total + Number(calcularSaldo(conta.id).saldoAtual), 0)

  return {
    mesReferencia,
    receitasPrevistas: receitasPrevistas.toFixed(2),
    receitasRealizadas: receitasRealizadas.toFixed(2),
    despesasPrevistas: despesasPrevistas.toFixed(2),
    despesasRealizadas: despesasRealizadas.toFixed(2),
    saldoRealizado: (receitasRealizadas - despesasRealizadas).toFixed(2),
    saldoProjetado: (receitasPrevistas - despesasPrevistas).toFixed(2),
    patrimonio: patrimonio.toFixed(2),
    quantidadeAtrasadas: atrasadas.length,
    valorAtrasado: atrasadas
      .reduce((total, transacao) => total + Number(transacao.valorPrevisto), 0)
      .toFixed(2),
  }
}

function calcularFluxo(mesReferencia: string): PontoFluxoCaixa[] {
  const base = parseISO(`${mesReferencia}-01`)
  const dias = eachDayOfInterval({ start: startOfMonth(base), end: endOfMonth(base) })
  const hojeIso = format(new Date(), 'yyyy-MM-dd')
  const transacoes = doMes(mesReferencia)

  let acumulado = estado.contas.reduce((total, conta) => total + Number(conta.saldoInicial), 0)

  return dias.map((data) => {
    const iso = format(data, 'yyyy-MM-dd')
    const doDia = transacoes.filter((transacao) => transacao.dataVencimento === iso)

    const entradas = doDia
      .filter((transacao) => transacao.tipoTransacao === 'Receita')
      .reduce((total, transacao) => total + Number(transacao.valorPrevisto), 0)
    const saidas = doDia
      .filter((transacao) => transacao.tipoTransacao === 'Despesa')
      .reduce((total, transacao) => total + Number(transacao.valorPrevisto), 0)

    acumulado += entradas - saidas

    return {
      data: iso,
      entradas: entradas.toFixed(2),
      saidas: saidas.toFixed(2),
      saldoAcumulado: acumulado.toFixed(2),
      // A partir de hoje tudo é projeção, não realizado.
      projetado: iso > hojeIso,
    }
  })
}

function calcularGastos(mesReferencia: string): GastoPorCategoria[] {
  const despesas = doMes(mesReferencia).filter(
    (transacao) => transacao.tipoTransacao === 'Despesa' && liquidados.has(transacao.status),
  )

  const porCategoria = new Map<string, number>()
  for (const transacao of despesas) {
    const chave = transacao.categoriaId ?? 'sem-categoria'
    const valor = Number(transacao.valorEfetivo ?? transacao.valorPrevisto)
    porCategoria.set(chave, (porCategoria.get(chave) ?? 0) + valor)
  }

  const total = [...porCategoria.values()].reduce((soma, valor) => soma + valor, 0)

  return [...porCategoria.entries()]
    .map(([categoriaId, valor]) => {
      const categoria = estado.categorias.find((item) => item.id === categoriaId)
      return {
        categoriaId,
        categoriaNome: categoria?.nome ?? 'Sem categoria',
        cor: categoria?.cor ?? '#94a3b8',
        valor: valor.toFixed(2),
        participacao: total > 0 ? valor / total : 0,
      }
    })
    .sort((a, b) => Number(b.valor) - Number(a.valor))
}

/** Exposto para inspeção no console durante o desenvolvimento. */
export const estadoSimulado = estado
