import clsx from 'clsx'
import { Botao } from '@/shared/components/Botao'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarData } from '@/shared/formatting/datas'
import { EtiquetaStatus } from './EtiquetaStatus'
import { ValorMonetario } from './ValorMonetario'
import { podeCancelar, podeEstornar, podeLiquidar, rotuloLiquidacao } from '../utils/rotulos'
import type { Transacao } from '../types'

interface TabelaTransacoesProps {
  transacoes: Transacao[]
  carregando: boolean
  aoEditar: (transacao: Transacao) => void
  aoLiquidar: (transacao: Transacao) => void
  aoEstornar: (transacao: Transacao) => void
  aoCancelar: (transacao: Transacao) => void
  aoReabrir: (transacao: Transacao) => void
}

export function TabelaTransacoes({
  transacoes,
  carregando,
  aoEditar,
  aoLiquidar,
  aoEstornar,
  aoCancelar,
  aoReabrir,
}: TabelaTransacoesProps) {
  return (
    <div className="overflow-x-auto rounded-xl border border-borda bg-superficie">
      <table className="w-full min-w-3xl text-left text-sm">
        <thead className="border-b border-borda bg-superficie-suave text-xs tracking-wide text-texto-suave uppercase">
          <tr>
            <th scope="col" className="px-4 py-3 font-medium">Vencimento</th>
            <th scope="col" className="px-4 py-3 font-medium">Descrição</th>
            <th scope="col" className="px-4 py-3 font-medium">Categoria</th>
            <th scope="col" className="px-4 py-3 font-medium">Conta</th>
            <th scope="col" className="px-4 py-3 font-medium">Status</th>
            <th scope="col" className="px-4 py-3 text-right font-medium">Valor</th>
            <th scope="col" className="px-4 py-3">
              <span className="sr-only">Ações</span>
            </th>
          </tr>
        </thead>

        <tbody className="divide-y divide-borda-suave">
          {carregando
            ? Array.from({ length: 5 }, (_, indice) => (
                <tr key={indice}>
                  <td colSpan={7} className="px-4 py-3">
                    <Esqueleto className="h-5 w-full" />
                  </td>
                </tr>
              ))
            : transacoes.map((transacao) => (
                <tr
                  key={transacao.id}
                  className={clsx(
                    'hover:bg-superficie-suave',
                    transacao.status === 'Cancelada' && 'opacity-60',
                  )}
                >
                  <td className="px-4 py-3 whitespace-nowrap text-texto">
                    {formatarData(transacao.dataVencimento)}
                  </td>

                  <td className="px-4 py-3">
                    <p className="font-medium text-texto-forte">{transacao.descricao}</p>
                    <div className="mt-0.5 flex flex-wrap items-center gap-1">
                      {/* Recorrente e parcelada são origens distintas da mesma ocorrência. */}
                      {transacao.recorrenciaId && (
                        <Etiqueta tom="informativo">Recorrente</Etiqueta>
                      )}
                      {transacao.numeroParcela && transacao.totalParcelas && (
                        <Etiqueta tom="informativo">
                          {transacao.numeroParcela}/{transacao.totalParcelas}
                        </Etiqueta>
                      )}
                      {transacao.tags.map((tag) => (
                        <Etiqueta key={tag}>{tag}</Etiqueta>
                      ))}
                    </div>
                  </td>

                  <td className="px-4 py-3">
                    {transacao.categoriaNome ? (
                      <span className="inline-flex items-center gap-1.5 text-texto">
                        <span
                          className="size-2 shrink-0 rounded-full"
                          style={{
                            backgroundColor:
                              transacao.categoriaCor ?? 'var(--color-texto-tenue)',
                          }}
                          aria-hidden="true"
                        />
                        {transacao.categoriaNome}
                      </span>
                    ) : (
                      <span className="text-texto-tenue">—</span>
                    )}
                  </td>

                  <td className="px-4 py-3 text-texto">{transacao.contaNome ?? '—'}</td>

                  <td className="px-4 py-3">
                    <EtiquetaStatus status={transacao.status} />
                  </td>

                  <td className="px-4 py-3 text-right">
                    <ValorMonetario
                      valor={transacao.valorEfetivo ?? transacao.valorPrevisto}
                      tipo={transacao.tipoTransacao}
                    />
                    {/* Previsto e efetivo divergindo é informação, não erro. */}
                    {transacao.valorEfetivo &&
                      transacao.valorEfetivo !== transacao.valorPrevisto && (
                        <p className="text-xs text-texto-tenue">
                          previsto: <ValorMonetario valor={transacao.valorPrevisto} tamanho="pequeno" />
                        </p>
                      )}
                  </td>

                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-1">
                      {podeLiquidar(transacao.status) && (
                        <Botao
                          tamanho="pequeno"
                          onClick={() => aoLiquidar(transacao)}
                          title={rotuloLiquidacao(transacao.tipoTransacao)}
                        >
                          Liquidar
                        </Botao>
                      )}

                      {podeEstornar(transacao.status) && (
                        <Botao
                          tamanho="pequeno"
                          variante="secundario"
                          onClick={() => aoEstornar(transacao)}
                          title="Voltar para Pendente"
                        >
                          Estornar
                        </Botao>
                      )}

                      {transacao.status === 'Cancelada' && (
                        <Botao
                          tamanho="pequeno"
                          variante="secundario"
                          onClick={() => aoReabrir(transacao)}
                        >
                          Reabrir
                        </Botao>
                      )}

                      <Botao
                        tamanho="pequeno"
                        variante="discreto"
                        onClick={() => aoEditar(transacao)}
                      >
                        Editar
                      </Botao>

                      {podeCancelar(transacao.status) && (
                        <Botao
                          tamanho="pequeno"
                          variante="discreto"
                          onClick={() => aoCancelar(transacao)}
                        >
                          Cancelar
                        </Botao>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
        </tbody>
      </table>
    </div>
  )
}
