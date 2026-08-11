import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CorpoCartao } from '@/shared/components/Cartao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarData } from '@/shared/formatting/datas'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { FormularioMovimentacao } from '../components/FormularioMovimentacao'
import { QuantidadeDeAtivo, ValorDaCarteira } from '../components/ValorDaCarteira'
import { useExcluirMovimentacao, useMovimentacoes } from '../hooks/usar-movimentacoes'
import { OPCOES_TIPO_ATIVO, ROTULO_TIPO_ATIVO } from '../utils/rotulos'
import type { FiltrosMovimentacao, TipoAtivo, TipoMovimentacao } from '../types'

const TOM_POR_TIPO: Record<TipoMovimentacao, 'positivo' | 'negativo' | 'informativo'> = {
  Compra: 'positivo',
  Venda: 'negativo',
  Provento: 'informativo',
}

export function PaginaMovimentacoes() {
  useTituloPagina('Movimentações')

  const [filtros, setFiltros] = useState<FiltrosMovimentacao>({ pagina: 1, tamanhoPagina: 25 })
  const [formularioAberto, setFormularioAberto] = useState(false)

  const { data: pagina, isPending } = useMovimentacoes(filtros)
  const excluir = useExcluirMovimentacao()

  return (
    <>
      <CabecalhoPagina
        titulo="Movimentações"
        descricao="O registro original. Preço médio, saldo e rentabilidade são calculados a partir daqui."
        acoes={
          <Botao icone="mais" onClick={() => setFormularioAberto(true)}>
            Nova movimentação
          </Botao>
        }
      />

      <Cartao className="mb-4">
        <CorpoCartao className="flex flex-wrap gap-3">
          <input
            type="search"
            placeholder="Buscar por código ou observação"
            defaultValue={filtros.texto ?? ''}
            onChange={(evento) =>
              setFiltros((atual) => ({
                ...atual,
                texto: evento.target.value || undefined,
                pagina: 1,
              }))
            }
            className="h-9 min-w-56 flex-1 rounded-lg border border-borda-forte bg-superficie px-3 text-sm text-texto-forte placeholder:text-texto-tenue focus:border-marca-600 focus:ring-2 focus:ring-marca-600/20 focus:outline-none"
          />

          <select
            aria-label="Tipo de ativo"
            value={filtros.tipoAtivo ?? ''}
            onChange={(evento) =>
              setFiltros((atual) => ({
                ...atual,
                tipoAtivo: (evento.target.value || undefined) as TipoAtivo | undefined,
                pagina: 1,
              }))
            }
            className="h-9 rounded-lg border border-borda-forte bg-superficie px-3 pr-8 text-sm text-texto-forte"
          >
            <option value="">Todos os tipos de ativo</option>
            {OPCOES_TIPO_ATIVO.map((opcao) => (
              <option key={opcao.valor} value={opcao.valor}>
                {opcao.rotulo}
              </option>
            ))}
          </select>

          <select
            aria-label="Operação"
            value={filtros.tipo ?? ''}
            onChange={(evento) =>
              setFiltros((atual) => ({
                ...atual,
                tipo: (evento.target.value || undefined) as TipoMovimentacao | undefined,
                pagina: 1,
              }))
            }
            className="h-9 rounded-lg border border-borda-forte bg-superficie px-3 pr-8 text-sm text-texto-forte"
          >
            <option value="">Todas as operações</option>
            <option value="Compra">Compra</option>
            <option value="Venda">Venda</option>
            <option value="Provento">Provento</option>
          </select>
        </CorpoCartao>
      </Cartao>

      {isPending ? (
        <Esqueleto className="h-80 w-full rounded-xl" />
      ) : (pagina?.itens ?? []).length === 0 ? (
        <EstadoVazio
          icone="lista"
          titulo="Nenhuma movimentação"
          descricao="Registre uma compra para começar a acompanhar a carteira."
        />
      ) : (
        <Cartao>
          <CorpoCartao className="overflow-x-auto p-0">
            <table className="w-full min-w-[52rem] text-sm">
              <thead>
                <tr className="border-b border-borda text-left text-xs text-texto-suave">
                  <th className="px-3 py-2 font-medium">Data</th>
                  <th className="px-3 py-2 font-medium">Ativo</th>
                  <th className="px-3 py-2 font-medium">Operação</th>
                  <th className="px-3 py-2 text-right font-medium">Quantidade</th>
                  <th className="px-3 py-2 text-right font-medium">Preço</th>
                  <th className="px-3 py-2 text-right font-medium">Custos</th>
                  <th className="px-3 py-2 text-right font-medium">Total</th>
                  <th className="px-3 py-2" />
                </tr>
              </thead>
              <tbody>
                {(pagina?.itens ?? []).map((movimentacao) => (
                  <tr
                    key={movimentacao.id}
                    className="border-b border-borda-suave last:border-0 hover:bg-superficie-suave"
                  >
                    <td className="px-3 py-2.5 whitespace-nowrap text-texto">
                      {formatarData(movimentacao.data)}
                    </td>
                    <td className="px-3 py-2.5">
                      <span className="font-medium text-texto-forte">{movimentacao.codigo}</span>
                      <span className="ml-2 text-xs text-texto-suave">
                        {ROTULO_TIPO_ATIVO[movimentacao.tipoAtivo]}
                      </span>
                    </td>
                    <td className="px-3 py-2.5">
                      <Etiqueta tom={TOM_POR_TIPO[movimentacao.tipo]}>{movimentacao.tipo}</Etiqueta>
                    </td>
                    <td className="px-3 py-2.5 text-right">
                      {/* Provento é gravado com quantidade 1 por convenção — mostrar isso na
                          coluna de quantidade seria informação falsa. */}
                      {movimentacao.tipo === 'Provento' ? (
                        <span className="text-texto-tenue">—</span>
                      ) : (
                        <QuantidadeDeAtivo valor={movimentacao.quantidade} />
                      )}
                    </td>
                    <td className="px-3 py-2.5 text-right">
                      {movimentacao.tipo === 'Provento' ? (
                        <span className="text-texto-tenue">—</span>
                      ) : (
                        <ValorDaCarteira valor={movimentacao.precoUnitario} />
                      )}
                    </td>
                    <td className="px-3 py-2.5 text-right">
                      <ValorDaCarteira valor={movimentacao.outrosCustos} />
                    </td>
                    <td className="px-3 py-2.5 text-right">
                      <ValorDaCarteira valor={movimentacao.valorLiquido} />
                    </td>
                    <td className="px-3 py-2.5 text-right">
                      <Botao
                        variante="discreto"
                        tamanho="pequeno"
                        disabled={excluir.isPending}
                        onClick={() => excluir.mutate(movimentacao.id)}
                      >
                        Excluir
                      </Botao>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </CorpoCartao>
        </Cartao>
      )}

      {pagina && pagina.totalPaginas > 1 && (
        <div className="mt-4 flex items-center justify-between text-sm text-texto-suave">
          <span>
            Página {pagina.pagina} de {pagina.totalPaginas} · {pagina.total} lançamento(s)
          </span>
          <div className="flex gap-2">
            <Botao
              variante="secundario"
              tamanho="pequeno"
              disabled={pagina.pagina <= 1}
              onClick={() => setFiltros((atual) => ({ ...atual, pagina: (atual.pagina ?? 1) - 1 }))}
            >
              Anterior
            </Botao>
            <Botao
              variante="secundario"
              tamanho="pequeno"
              disabled={pagina.pagina >= pagina.totalPaginas}
              onClick={() => setFiltros((atual) => ({ ...atual, pagina: (atual.pagina ?? 1) + 1 }))}
            >
              Próxima
            </Botao>
          </div>
        </div>
      )}

      <FormularioMovimentacao
        aberto={formularioAberto}
        aoFechar={() => setFormularioAberto(false)}
      />
    </>
  )
}
