import { format, parseISO, isValid, startOfMonth, endOfMonth, addMonths } from 'date-fns'
import { ptBR } from 'date-fns/locale'

/**
 * As quatro datas do domínio (competência, vencimento, liquidação, criação — D-012)
 * trafegam como `YYYY-MM-DD` (data pura) ou ISO completo (carimbos de sistema).
 *
 * Cuidado deliberado: `new Date('2026-08-10')` é interpretado como UTC e pode
 * exibir 09/08 no fuso do Brasil. Por isso datas puras são convertidas manualmente,
 * nunca pelo construtor do `Date`.
 */

/** `2026-08-10` → `Date` local, sem deslocamento de fuso. */
export function paraDataLocal(iso: string): Date {
  const somenteData = /^\d{4}-\d{2}-\d{2}$/.test(iso)
  if (somenteData) {
    const [ano, mes, dia] = iso.split('-').map(Number)
    return new Date(ano, mes - 1, dia)
  }
  return parseISO(iso)
}

/** `2026-08-10` → `10/08/2026`. */
export function formatarData(iso: string | null | undefined): string {
  if (!iso) return '—'
  const data = paraDataLocal(iso)
  return isValid(data) ? format(data, 'dd/MM/yyyy', { locale: ptBR }) : '—'
}

/** `2026-08-10` → `10 de agosto de 2026`. */
export function formatarDataPorExtenso(iso: string | null | undefined): string {
  if (!iso) return '—'
  const data = paraDataLocal(iso)
  return isValid(data) ? format(data, "d 'de' MMMM 'de' yyyy", { locale: ptBR }) : '—'
}

export function formatarDataHora(iso: string | null | undefined): string {
  if (!iso) return '—'
  const data = paraDataLocal(iso)
  return isValid(data) ? format(data, 'dd/MM/yyyy HH:mm', { locale: ptBR }) : '—'
}

/** `Date` → `2026-08-10`, formato aceito pela API e por `<input type="date">`. */
export function paraIsoData(data: Date): string {
  return format(data, 'yyyy-MM-dd')
}

export function hojeIso(): string {
  return paraIsoData(new Date())
}

/** Competência no formato `2026-08`, usado por dashboard, orçamento e fatura. */
export function mesReferenciaAtual(): string {
  return format(new Date(), 'yyyy-MM')
}

/** `2026-08` → `Agosto de 2026`. */
export function formatarMesReferencia(mes: string): string {
  const data = paraDataLocal(`${mes}-01`)
  if (!isValid(data)) return mes
  const texto = format(data, "MMMM 'de' yyyy", { locale: ptBR })
  return texto.charAt(0).toUpperCase() + texto.slice(1)
}

/** `2026-08` + deslocamento em meses → `2026-09`. */
export function deslocarMesReferencia(mes: string, meses: number): string {
  return format(addMonths(paraDataLocal(`${mes}-01`), meses), 'yyyy-MM')
}

/** Primeiro e último dia do mês de referência, prontos para filtro de período. */
export function intervaloDoMes(mes: string): { inicio: string; fim: string } {
  const base = paraDataLocal(`${mes}-01`)
  return { inicio: paraIsoData(startOfMonth(base)), fim: paraIsoData(endOfMonth(base)) }
}

/**
 * Dias entre hoje e o vencimento. Negativo = atrasado.
 * Serve só para exibição — o status `Atrasada` é persistido pelo job diário (D-008),
 * a interface nunca deve recalculá-lo por conta própria.
 */
export function diasAteVencimento(dataVencimento: string): number {
  const vencimento = paraDataLocal(dataVencimento)
  const hoje = new Date()
  hoje.setHours(0, 0, 0, 0)
  vencimento.setHours(0, 0, 0, 0)
  return Math.round((vencimento.getTime() - hoje.getTime()) / 86_400_000)
}
