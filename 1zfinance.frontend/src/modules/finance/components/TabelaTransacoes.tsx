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
    <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
      <table className="w-full min-w-3xl text-left text-sm">
        <thead className="border-b border-slate-200 bg-slate-50 text-xs tracking-wide text-slate-500 uppercase">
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

        <tbody className="divide-y divide-slate-100">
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
                    'hover:bg-slate-50',
                    transacao.status === 'Cancelada' && 'opacity-60',
                  )}
                >
                  <td className="px-4 py-3 whitespace-nowrap text-slate-600">
                    {formatarData(transacao.dataVencimento)}
                  </td>

                  <td className="px-4 py-3">
                    <p className="font-medium text-slate-900">{transacao.descricao}</p>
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
                      <span className="inline-flex items-center gap-1.5 text-slate-600">
                        <span
                          className="size-2 shrink-0 rounded-full"
                          style={{ backgroundColor: transacao.categoriaCor ?? '#94a3b8' }}
                          aria-hidden="true"
                        />
                        {transacao.categoriaNome}
                      </span>
                    ) : (
                      <span className="text-slate-400">—</span>
                    )}
                  </td>

                  <td className="px-4 py-3 text-slate-600">{transacao.contaNome ?? '—'}</td>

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
                        <p className="text-xs text-slate-400">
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
