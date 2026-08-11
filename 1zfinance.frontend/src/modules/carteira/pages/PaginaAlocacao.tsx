import { useEffect, useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { PainelDeAlocacao } from '../components/PainelDeAlocacao'
import { useAlocacao, useDefinirAlocacao, useResumoDaCarteira } from '../hooks/usar-dashboard-carteira'
import { ROTULO_TIPO_ATIVO, TIPOS_DE_ATIVO } from '../utils/rotulos'
import type { TipoAtivo } from '../types'

type Metas = Record<TipoAtivo, string>

const METAS_VAZIAS = Object.fromEntries(TIPOS_DE_ATIVO.map((tipo) => [tipo, ''])) as Metas

/**
 * Meta de alocação por classe de ativo (C-04).
 *
 * A meta é por classe, não por papel: é como alocação de carteira normalmente se
 * pensa, e uma meta por ticker teria cadastro tedioso e uma soma que quase nunca
 * fecha 100%.
 *
 * A soma **não precisa** fechar 100% para salvar — quem quer definir só "30% em
 * FIIs" e pensar no resto depois não é impedido. O total é mostrado como aviso.
 */
export function PaginaAlocacao() {
  useTituloPagina('Alocação')

  const { data: salvas, isPending } = useAlocacao()
  const { data: resumo } = useResumoDaCarteira()
  const definir = useDefinirAlocacao()

  const [metas, setMetas] = useState<Metas>(METAS_VAZIAS)

  useEffect(() => {
    if (!salvas) return

    const carregadas = { ...METAS_VAZIAS }

    for (const meta of salvas) {
      carregadas[meta.tipoAtivo] = Number(meta.percentualIdeal)
        .toFixed(2)
        .replace('.', ',')
    }

    setMetas(carregadas)
  }, [salvas])

  const total = TIPOS_DE_ATIVO.reduce(
    (soma, tipo) => soma + (Number(metas[tipo].replace(',', '.')) || 0),
    0,
  )

  function salvar() {
    definir.mutate({
      metas: TIPOS_DE_ATIVO.filter((tipo) => Number(metas[tipo].replace(',', '.')) > 0).map(
        (tipo) => ({
          tipoAtivo: tipo,
          percentualIdeal: metas[tipo].replace(',', '.'),
        }),
      ),
    })
  }

  return (
    <>
      <CabecalhoPagina
        titulo="Alocação ideal"
        descricao="Quanto você quer manter de cada classe. É daqui que sai o indicador “Comprar?”."
        acoes={
          <Botao onClick={salvar} carregando={definir.isPending}>
            Salvar alocação
          </Botao>
        }
      />

      <div className="grid gap-6 lg:grid-cols-2">
        <Cartao>
          <CabecalhoCartao
            titulo="Metas por classe"
            descricao="Deixe em branco ou zero para remover a meta de uma classe."
          />
          <CorpoCartao className="flex flex-col gap-3">
            {isPending ? (
              <Esqueleto className="h-48 w-full" />
            ) : (
              <>
                {TIPOS_DE_ATIVO.map((tipo) => (
                  <label key={tipo} className="flex items-center justify-between gap-4">
                    <span className="text-sm text-texto">{ROTULO_TIPO_ATIVO[tipo]}</span>
                    <span className="flex items-center gap-2">
                      <input
                        inputMode="decimal"
                        value={metas[tipo]}
                        onChange={(evento) =>
                          setMetas((atual) => ({ ...atual, [tipo]: evento.target.value }))
                        }
                        placeholder="0"
                        className="h-9 w-24 rounded-lg border border-borda-forte bg-superficie px-3 text-right text-sm text-texto-forte focus:border-marca-600 focus:ring-2 focus:ring-marca-600/20 focus:outline-none"
                      />
                      <span className="text-sm text-texto-suave">%</span>
                    </span>
                  </label>
                ))}

                <p
                  className={
                    Math.abs(total - 100) < 0.01
                      ? 'mt-2 border-t border-borda-suave pt-3 text-sm text-texto-suave'
                      : 'mt-2 border-t border-borda-suave pt-3 text-sm text-amber-700 dark:text-amber-300'
                  }
                >
                  Total: {total.toLocaleString('pt-BR', { maximumFractionDigits: 2 })}%
                  {Math.abs(total - 100) >= 0.01 && ' — não fecha 100%, mas pode ser salvo assim.'}
                </p>
              </>
            )}
          </CorpoCartao>
        </Cartao>

        <Cartao>
          <CabecalhoCartao
            titulo="Situação atual"
            descricao="Como a carteira está distribuída hoje, contra as metas salvas."
          />
          <CorpoCartao>
            <PainelDeAlocacao alocacoes={resumo?.alocacoes ?? []} />
          </CorpoCartao>
        </Cartao>
      </div>
    </>
  )
}
