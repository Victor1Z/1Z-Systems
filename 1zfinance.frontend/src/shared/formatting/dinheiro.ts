import { configuracao } from '@/app/configuration'

/**
 * Dinheiro no 1Z Systems.
 *
 * D-014 proíbe ponto flutuante para valores monetários. No frontend isso vira
 * uma regra prática: **nunca somar nem multiplicar valores em `number`**.
 * A API entrega e recebe `decimal` serializado como string; aqui só convertemos
 * para exibição e de volta para envio. Todo cálculo financeiro é do backend.
 */

const formatador = new Intl.NumberFormat(configuracao.locale, {
  style: 'currency',
  currency: configuracao.moeda,
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})

const formatadorSemSimbolo = new Intl.NumberFormat(configuracao.locale, {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})

/** Valor decimal (string ou number vindo da API) → `R$ 1.500,00`. */
export function formatarDinheiro(valor: string | number | null | undefined): string {
  if (valor === null || valor === undefined || valor === '') {
    return formatador.format(0)
  }
  const numero = typeof valor === 'string' ? Number(valor) : valor
  return Number.isFinite(numero) ? formatador.format(numero) : formatador.format(0)
}

/** Igual a `formatarDinheiro`, sem o símbolo — para tabelas com coluna própria. */
export function formatarDinheiroSemSimbolo(valor: string | number | null | undefined): string {
  const numero = typeof valor === 'string' ? Number(valor) : (valor ?? 0)
  return Number.isFinite(numero) ? formatadorSemSimbolo.format(numero as number) : '0,00'
}

/**
 * Dinheiro com sinal explícito conforme o movimento.
 * Transferências não recebem sinal: não são receita nem despesa (D-011).
 */
export function formatarDinheiroComSinal(
  valor: string | number,
  movimento: 'entrada' | 'saida' | 'neutro',
): string {
  const formatado = formatarDinheiro(valor)
  if (movimento === 'entrada') return `+ ${formatado}`
  if (movimento === 'saida') return `− ${formatado}`
  return formatado
}

/** `"R$ 1.234,56"` ou `"1.234,56"` digitado pelo usuário → `"1234.56"` para a API. */
export function paraDecimalDaApi(entrada: string): string {
  const limpo = entrada
    .replace(/[^\d,.-]/g, '')
    .replace(/\./g, '')
    .replace(',', '.')
  const numero = Number(limpo)
  return Number.isFinite(numero) ? numero.toFixed(2) : '0.00'
}

/** Máscara progressiva para digitação em campo de valor: `123456` → `1.234,56`. */
export function mascararDinheiro(entrada: string): string {
  const digitos = entrada.replace(/\D/g, '').slice(0, 15)
  if (digitos === '') return ''
  const centavos = digitos.padStart(3, '0')
  const inteiro = centavos.slice(0, -2).replace(/^0+(?=\d)/, '')
  return `${Number(inteiro).toLocaleString(configuracao.locale)},${centavos.slice(-2)}`
}

export function formatarPercentual(valor: number, casas = 1): string {
  return new Intl.NumberFormat(configuracao.locale, {
    style: 'percent',
    minimumFractionDigits: casas,
    maximumFractionDigits: casas,
  }).format(valor)
}
