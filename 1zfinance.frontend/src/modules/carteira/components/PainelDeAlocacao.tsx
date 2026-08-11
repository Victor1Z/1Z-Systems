import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { PercentualDaCarteira, ValorDaCarteira } from './ValorDaCarteira'
import { ROTULO_TIPO_ATIVO } from '../utils/rotulos'
import type { Alocacao } from '../types'

interface PainelDeAlocacaoProps {
  alocacoes: Alocacao[]
  carregando?: boolean
}

/**
 * Participação real × meta, por classe de ativo (C-04).
 *
 * A barra mostra o percentual atual; o traço vertical marca a meta. Ver os dois
 * na mesma linha é o ponto: o número que importa não é "quanto tenho em FIIs",
 * é "quanto falta para chegar onde eu quero".
 */
export function PainelDeAlocacao({ alocacoes, carregando = false }: PainelDeAlocacaoProps) {
  if (carregando) {
    return <Esqueleto className="h-40 w-full" />
  }

  if (alocacoes.length === 0) {
    return (
      <p className="py-8 text-center text-sm text-texto-suave">
        Nenhuma classe em carteira e nenhuma meta definida.
      </p>
    )
  }

  return (
    <ul className="flex flex-col gap-4">
      {alocacoes.map((alocacao) => {
        const atual = alocacao.percentualAtual === null ? null : Number(alocacao.percentualAtual)
        const ideal = alocacao.percentualIdeal === null ? null : Number(alocacao.percentualIdeal)

        return (
          <li key={alocacao.tipoAtivo} className="flex flex-col gap-1.5">
            <div className="flex items-baseline justify-between gap-2">
              <span className="text-sm font-medium text-texto-forte">
                {ROTULO_TIPO_ATIVO[alocacao.tipoAtivo]}
              </span>
              <span className="flex items-center gap-2 text-xs">
                <PercentualDaCarteira valor={alocacao.percentualAtual} />
                {ideal !== null && (
                  <span className="text-texto-tenue">
                    de <PercentualDaCarteira valor={alocacao.percentualIdeal} />
                  </span>
                )}
                {alocacao.comprar && <Etiqueta tom="positivo">Comprar</Etiqueta>}
              </span>
            </div>

            <div className="relative h-2 overflow-hidden rounded-full bg-superficie-forte">
              <div
                className="h-full rounded-full bg-marca-600"
                style={{ width: `${Math.min(atual ?? 0, 100)}%` }}
              />
              {ideal !== null && (
                <span
                  aria-hidden="true"
                  title={`Meta: ${ideal}%`}
                  className="absolute top-0 h-full w-0.5 bg-texto-forte/60"
                  style={{ left: `${Math.min(ideal, 100)}%` }}
                />
              )}
            </div>

            <div className="flex justify-between text-xs text-texto-suave">
              <ValorDaCarteira valor={alocacao.saldoAtual} tamanho="pequeno" />
              {alocacao.valorParaAtingirMeta && (
                <span>
                  Faltam <ValorDaCarteira valor={alocacao.valorParaAtingirMeta} tamanho="pequeno" />{' '}
                  para a meta
                </span>
              )}
            </div>
          </li>
        )
      })}
    </ul>
  )
}
