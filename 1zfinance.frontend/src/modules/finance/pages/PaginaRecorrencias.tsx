import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarData } from '@/shared/formatting/datas'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { FormularioRecorrencia } from '../components/FormularioRecorrencia'
import { ValorMonetario } from '../components/ValorMonetario'
import {
  useEncerrarRecorrencia,
  useGerarOcorrencias,
  useRecorrencias,
} from '../hooks/usar-recorrencias'
import { ROTULO_TIPO_ENCERRAMENTO, descreverFrequencia } from '../utils/rotulos'
import type { Recorrencia } from '../types'

export function PaginaRecorrencias() {
  useTituloPagina('Recorrências')

  const { data: recorrencias, isPending } = useRecorrencias()
  const encerrar = useEncerrarRecorrencia()
  const gerar = useGerarOcorrencias()

  const [formularioAberto, setFormularioAberto] = useState(false)
  const [emEdicao, setEmEdicao] = useState<Recorrencia | null>(null)

  function abrir(recorrencia: Recorrencia | null) {
    setEmEdicao(recorrencia)
    setFormularioAberto(true)
  }

  return (
    <>
      <CabecalhoPagina
        titulo="Recorrências"
        descricao="Regras que geram lançamentos automaticamente. Diferente de parcelamento, podem não ter fim."
        acoes={
          <Botao icone="mais" onClick={() => abrir(null)}>
            Nova recorrência
          </Botao>
        }
      />

      {isPending ? (
        <div className="flex flex-col gap-3">
          {Array.from({ length: 3 }, (_, indice) => (
            <Esqueleto key={indice} className="h-24 w-full rounded-xl" />
          ))}
        </div>
      ) : (recorrencias ?? []).length === 0 ? (
        <EstadoVazio
          icone="repetir"
          titulo="Nenhuma recorrência configurada"
          descricao="Cadastre aluguel, salário, assinaturas — tudo o que se repete em intervalo fixo."
        />
      ) : (
        <div className="overflow-x-auto rounded-xl border border-borda bg-superficie">
          <table className="w-full min-w-3xl text-left text-sm">
            <thead className="border-b border-borda bg-superficie-suave text-xs tracking-wide text-texto-suave uppercase">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">Descrição</th>
                <th scope="col" className="px-4 py-3 font-medium">Frequência</th>
                <th scope="col" className="px-4 py-3 font-medium">Próxima</th>
                <th scope="col" className="px-4 py-3 font-medium">Encerramento</th>
                <th scope="col" className="px-4 py-3 font-medium">Geradas</th>
                <th scope="col" className="px-4 py-3 text-right font-medium">Valor</th>
                <th scope="col" className="px-4 py-3">
                  <span className="sr-only">Ações</span>
                </th>
              </tr>
            </thead>

            <tbody className="divide-y divide-borda-suave">
              {(recorrencias ?? []).map((recorrencia) => (
                <tr key={recorrencia.id} className="hover:bg-superficie-suave">
                  <td className="px-4 py-3">
                    <p className="font-medium text-texto-forte">{recorrencia.descricao}</p>
                    <div className="mt-0.5 flex gap-1">
                      <Etiqueta tom={recorrencia.tipoTransacao === 'Receita' ? 'positivo' : 'neutro'}>
                        {recorrencia.tipoTransacao}
                      </Etiqueta>
                      {recorrencia.valorVariavel && <Etiqueta tom="atencao">Valor variável</Etiqueta>}
                      {!recorrencia.ativa && <Etiqueta tom="neutro">Encerrada</Etiqueta>}
                    </div>
                  </td>

                  <td className="px-4 py-3 text-texto">
                    {descreverFrequencia(
                      recorrencia.intervaloFrequencia,
                      recorrencia.unidadeFrequencia,
                    )}
                  </td>

                  <td className="px-4 py-3 whitespace-nowrap text-texto">
                    {formatarData(recorrencia.proximaExecucao)}
                  </td>

                  <td className="px-4 py-3 text-texto">
                    {ROTULO_TIPO_ENCERRAMENTO[recorrencia.tipoEncerramento]}
                    {recorrencia.dataFim && ` · ${formatarData(recorrencia.dataFim)}`}
                    {recorrencia.quantidadeOcorrencias &&
                      ` · ${recorrencia.quantidadeOcorrencias}×`}
                  </td>

                  <td className="tabular px-4 py-3 text-texto">
                    {recorrencia.ocorrenciasGeradas}
                  </td>

                  <td className="px-4 py-3 text-right">
                    <ValorMonetario
                      valor={recorrencia.valorPadrao}
                      tipo={recorrencia.tipoTransacao}
                    />
                  </td>

                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-1">
                      {/* Idempotente: acionar duas vezes não duplica ocorrência. */}
                      <Botao
                        tamanho="pequeno"
                        variante="secundario"
                        disabled={!recorrencia.ativa}
                        carregando={gerar.isPending && gerar.variables === recorrencia.id}
                        onClick={() => gerar.mutate(recorrencia.id)}
                      >
                        Gerar ocorrências
                      </Botao>

                      <Botao
                        tamanho="pequeno"
                        variante="discreto"
                        onClick={() => abrir(recorrencia)}
                      >
                        Editar
                      </Botao>

                      {recorrencia.ativa && (
                        <Botao
                          tamanho="pequeno"
                          variante="discreto"
                          onClick={() => encerrar.mutate(recorrencia.id)}
                        >
                          Encerrar
                        </Botao>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <FormularioRecorrencia
        aberto={formularioAberto}
        recorrencia={emEdicao}
        aoFechar={() => setFormularioAberto(false)}
      />
    </>
  )
}
