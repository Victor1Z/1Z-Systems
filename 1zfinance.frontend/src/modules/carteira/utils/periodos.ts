import type { PeriodoDoDashboard } from '../types'

/**
 * Atalhos de período do dashboard — os mesmos filtros que a especificação pede.
 */
export const PERIODOS: { valor: PeriodoDoDashboard; rotulo: string }[] = [
  { valor: 'hoje', rotulo: 'Hoje' },
  { valor: '7d', rotulo: '7 dias' },
  { valor: '30d', rotulo: '30 dias' },
  { valor: '6m', rotulo: '6 meses' },
  { valor: '1a', rotulo: '1 ano' },
  { valor: 'tudo', rotulo: 'Tudo' },
]

function paraDataIso(data: Date): string {
  return data.toISOString().slice(0, 10)
}

/**
 * Traduz o atalho para o intervalo que a API espera.
 *
 * `desde` recorta apenas a **exibição** da curva: o custo acumulado no primeiro
 * dia da janela já considera tudo o que veio antes dela — quem investe há anos
 * não vê a curva de "30 dias" começando do zero. Quem faz esse corte é o
 * backend; aqui só se escolhe a janela.
 */
export function intervaloDoPeriodo(periodo: PeriodoDoDashboard): {
  desde?: string
  ate?: string
} {
  if (periodo === 'tudo' || periodo === 'personalizado') {
    return {}
  }

  const hoje = new Date()
  const desde = new Date(hoje)

  switch (periodo) {
    case 'hoje':
      break
    case '7d':
      desde.setDate(desde.getDate() - 7)
      break
    case '30d':
      desde.setDate(desde.getDate() - 30)
      break
    case '6m':
      desde.setMonth(desde.getMonth() - 6)
      break
    case '1a':
      desde.setFullYear(desde.getFullYear() - 1)
      break
  }

  return { desde: paraDataIso(desde), ate: paraDataIso(hoje) }
}
