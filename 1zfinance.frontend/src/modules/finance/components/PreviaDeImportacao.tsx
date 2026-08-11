import { useMemo, useState } from 'react'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { formatarData } from '@/shared/formatting/datas'
import { formatarDinheiro } from '@/shared/formatting/dinheiro'
import { useCategorias } from '../hooks/usar-categorias'
import { useContas } from '../hooks/usar-contas'
import { useConfirmarImportacao, useDescartarImportacao } from '../hooks/usar-importacoes'
import {
  ROTULO_CLASSIFICACAO_IMPORTACAO,
  ROTULO_SITUACAO_ITEM,
  classificacoesPossiveis,
} from '../utils/rotulos'
import { FormularioRegraImportacao } from './FormularioRegraImportacao'
import { ValorMonetario } from './ValorMonetario'
import type {
  AjusteItemImportacao,
  ClassificacaoImportacao,
  ItemImportacao,
  PreviaImportacao,
  SituacaoItemImportacao,
} from '../types'

interface PreviaDeImportacaoProps {
  previa: PreviaImportacao
  aoConcluir: () => void
}

const TOM_DA_SITUACAO: Record<SituacaoItemImportacao, 'neutro' | 'atencao' | 'positivo' | 'negativo'> = {
  Pronto: 'positivo',
  Duplicado: 'neutro',
  RequerContaDestino: 'atencao',
  Importado: 'positivo',
  Ignorado: 'neutro',
}

/**
 * Passos 3 a 5 do fluxo obrigatório: revisar duplicidades, ajustar categoria e
 * confirmar. **Nada foi gravado ainda** — o lote fica pendente até o botão de
 * confirmar, e é isso que torna esta tela a última chance de revisão.
 *
 * Os ajustes vivem em estado local e vão inteiros na confirmação. Enviar só o
 * que mudou economizaria payload e custaria a garantia de que o que o usuário
 * vê na tela é exatamente o que o backend vai gravar.
 */
export function PreviaDeImportacao({ previa, aoConcluir }: PreviaDeImportacaoProps) {
  const { importacao, itens } = previa

  const { data: contas } = useContas()
  const { data: categorias } = useCategorias()
  const confirmar = useConfirmarImportacao(importacao.id)
  const descartar = useDescartarImportacao()

  const [lancarComoLiquidada, setLancarComoLiquidada] = useState(true)
  const [itemDaRegra, setItemDaRegra] = useState<ItemImportacao | null>(null)
  const [ajustes, setAjustes] = useState<Record<string, AjusteItemImportacao>>(() =>
    Object.fromEntries(itens.map((item) => [item.id, ajusteInicial(item)])),
  )

  const outrasContas = (contas ?? []).filter(
    (conta) => conta.ativa && conta.id !== importacao.contaId,
  )

  function alterar(itemId: string, mudanca: Partial<AjusteItemImportacao>) {
    setAjustes((atual) => ({ ...atual, [itemId]: { ...atual[itemId], ...mudanca } }))
  }

  const resumo = useMemo(() => {
    let incluidos = 0
    let bloqueados = 0
    let entradas = 0
    let saidas = 0

    for (const item of itens) {
      const ajuste = ajustes[item.id]

      if (!ajuste?.incluir || item.situacao === 'Duplicado') continue

      // Transferência sem a outra ponta escolhida não pode ser gravada: no D-017
      // ela é um par de linhas, e o extrato só mostra um lado.
      if (ajuste.classificacao === 'TransferenciaInterna' && !ajuste.contaContrapartidaId) {
        bloqueados += 1
        continue
      }

      incluidos += 1

      // Soma só para conferência visual contra o LEDGERBAL do arquivo. Nenhum
      // cálculo financeiro do sistema sai daqui — quem calcula saldo é o backend.
      if (item.ehCredito) entradas += Number(item.valor)
      else saidas += Number(item.valor)
    }

    return { incluidos, bloqueados, entradas, saidas }
  }, [itens, ajustes])

  const jaConcluida = importacao.status !== 'Pendente'

  function enviar() {
    confirmar.mutate(
      { ajustes: Object.values(ajustes), lancarComoLiquidada },
      { onSuccess: aoConcluir },
    )
  }

  return (
    <div className="flex flex-col gap-4">
      <Cartao>
        <CabecalhoCartao
          titulo={importacao.nomeDoArquivo}
          descricao={[
            importacao.instituicaoOrigem,
            `${formatarData(importacao.periodoInicio)} a ${formatarData(importacao.periodoFim)}`,
            `${importacao.quantidadeLida} transações`,
          ]
            .filter(Boolean)
            .join(' · ')}
        />
        <CorpoCartao className="flex flex-col gap-4">
          {previa.arquivoJaEnviado && (
            <Aviso tom="atencao">
              Este mesmo arquivo já tem uma importação pendente nesta conta. Seguir em frente não
              duplica lançamento — as linhas já gravadas aparecem abaixo como “já importado”.
            </Aviso>
          )}

          {importacao.quantidadeDuplicada > 0 && (
            <Aviso tom="neutro">
              {importacao.quantidadeDuplicada} linha(s) já existem nesta conta e ficam de fora.
            </Aviso>
          )}

          {resumo.bloqueados > 0 && (
            <Aviso tom="atencao">
              {resumo.bloqueados} transferência(s) esperando a conta da outra ponta. Escolha a
              conta ou desmarque a linha para concluir.
            </Aviso>
          )}

          <div className="grid gap-4 sm:grid-cols-4">
            <Indicador rotulo="A importar" valor={String(resumo.incluidos)} />
            <Indicador rotulo="Entradas" valor={formatarDinheiro(resumo.entradas)} />
            <Indicador rotulo="Saídas" valor={formatarDinheiro(resumo.saidas)} />
            <Indicador
              rotulo="Saldo no extrato"
              valor={importacao.saldoInformado ? formatarDinheiro(importacao.saldoInformado) : '—'}
              dica="Informado pelo banco no arquivo"
            />
          </div>

          {!jaConcluida && (
            <label className="flex cursor-pointer items-start gap-3 rounded-lg border border-borda p-3 hover:bg-superficie-suave">
              <input
                type="checkbox"
                checked={lancarComoLiquidada}
                onChange={(evento) => setLancarComoLiquidada(evento.target.checked)}
                className="mt-0.5 size-4 rounded border-borda-forte text-marca-texto focus:ring-marca-600"
              />
              <span className="flex flex-col">
                <span className="text-sm font-medium text-texto">
                  Lançar como já pago/recebido
                </span>
                <span className="text-xs text-texto-suave">
                  Extrato só traz o que já aconteceu — é assim que o saldo calculado fecha com o
                  saldo do arquivo. Desmarque para importar tudo como pendente.
                </span>
              </span>
            </label>
          )}
        </CorpoCartao>
      </Cartao>

      <Cartao className="overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[64rem] text-sm">
            <thead className="bg-superficie-suave text-left text-xs font-medium text-texto-suave">
              <tr>
                <th className="w-10 px-3 py-2.5" aria-label="Incluir" />
                <th className="px-3 py-2.5">Data</th>
                <th className="px-3 py-2.5">Descrição no extrato</th>
                <th className="px-3 py-2.5 text-right">Valor</th>
                <th className="px-3 py-2.5">Lançar como</th>
                <th className="px-3 py-2.5">Categoria / conta</th>
                <th className="px-3 py-2.5">Situação</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-borda-suave">
              {itens.map((item) => (
                <LinhaDoExtrato
                  key={item.id}
                  item={item}
                  ajuste={ajustes[item.id]}
                  somenteLeitura={jaConcluida}
                  categorias={categorias ?? []}
                  outrasContas={outrasContas}
                  aoAlterar={(mudanca) => alterar(item.id, mudanca)}
                  aoCriarRegra={() => setItemDaRegra(item)}
                />
              ))}
            </tbody>
          </table>
        </div>
      </Cartao>

      {!jaConcluida && (
        <div className="flex flex-wrap items-center justify-end gap-2">
          <Botao
            variante="secundario"
            carregando={descartar.isPending}
            onClick={() => descartar.mutate(importacao.id, { onSuccess: aoConcluir })}
          >
            Descartar
          </Botao>
          <Botao
            icone="check"
            carregando={confirmar.isPending}
            disabled={resumo.incluidos === 0 || resumo.bloqueados > 0}
            onClick={enviar}
          >
            Importar {resumo.incluidos} lançamento(s)
          </Botao>
        </div>
      )}

      <FormularioRegraImportacao
        aberto={itemDaRegra !== null}
        item={itemDaRegra}
        aoFechar={() => setItemDaRegra(null)}
      />
    </div>
  )
}

/**
 * Duplicata entra desmarcada: ela é mostrada de propósito — esconder faria o
 * extrato parecer incompleto —, mas não volta ao lote por omissão.
 */
function ajusteInicial(item: ItemImportacao): AjusteItemImportacao {
  return {
    itemId: item.id,
    incluir: item.situacao !== 'Duplicado' && item.situacao !== 'Ignorado',
    classificacao: item.classificacao,
    categoriaId: item.categoriaId,
    contaContrapartidaId: item.contaContrapartidaId,
  }
}

interface LinhaProps {
  item: ItemImportacao
  ajuste: AjusteItemImportacao | undefined
  somenteLeitura: boolean
  categorias: { id: string; nome: string; tipoCategoria: string; ativa: boolean }[]
  outrasContas: { id: string; nome: string }[]
  aoAlterar: (mudanca: Partial<AjusteItemImportacao>) => void
  aoCriarRegra: () => void
}

function LinhaDoExtrato({
  item,
  ajuste,
  somenteLeitura,
  categorias,
  outrasContas,
  aoAlterar,
  aoCriarRegra,
}: LinhaProps) {
  if (!ajuste) return null

  const ehTransferencia = ajuste.classificacao === 'TransferenciaInterna'
  const ehDuplicado = item.situacao === 'Duplicado'
  const bloqueado = somenteLeitura || ehDuplicado

  // A direção do dinheiro vem do banco e não é editável: só a natureza do
  // lançamento é escolha do usuário.
  const tipoDaCategoria = item.ehCredito ? 'Receita' : 'Despesa'
  const categoriasDoTipo = categorias.filter(
    (categoria) => categoria.ativa && categoria.tipoCategoria === tipoDaCategoria,
  )

  const situacaoExibida: SituacaoItemImportacao = !ajuste.incluir
    ? ehDuplicado
      ? 'Duplicado'
      : 'Ignorado'
    : ehTransferencia && !ajuste.contaContrapartidaId
      ? 'RequerContaDestino'
      : item.situacao === 'Importado'
        ? 'Importado'
        : 'Pronto'

  return (
    <tr className={ajuste.incluir ? undefined : 'bg-superficie-suave/60 text-texto-tenue'}>
      <td className="px-3 py-2">
        <input
          type="checkbox"
          checked={ajuste.incluir}
          disabled={bloqueado}
          onChange={(evento) => aoAlterar({ incluir: evento.target.checked })}
          aria-label={`Incluir ${item.memo}`}
          title={ehDuplicado ? 'Já existe nesta conta com o mesmo identificador do banco' : undefined}
          className="size-4 rounded border-borda-forte text-marca-texto focus:ring-marca-600 disabled:opacity-40"
        />
      </td>

      <td className="px-3 py-2 whitespace-nowrap text-texto">
        {formatarData(item.dataMovimento)}
      </td>

      <td className="max-w-md px-3 py-2">
        <p className="truncate text-texto-forte" title={item.memo}>
          {item.memo}
        </p>
        <div className="mt-0.5 flex items-center gap-2">
          {item.regraAplicada && (
            <span className="text-xs text-texto-tenue">via {item.regraAplicada}</span>
          )}
          {!somenteLeitura && (
            <button
              type="button"
              onClick={aoCriarRegra}
              className="text-xs font-medium text-marca-texto hover:underline"
            >
              criar regra
            </button>
          )}
        </div>
      </td>

      <td className="px-3 py-2 text-right">
        <ValorMonetario valor={item.valor} tipo={item.tipoTransacao} />
      </td>

      <td className="px-3 py-2">
        <select
          value={ajuste.classificacao}
          disabled={bloqueado}
          onChange={(evento) =>
            aoAlterar({
              classificacao: evento.target.value as ClassificacaoImportacao,
              // Trocar a natureza zera o outro lado: transferência não tem
              // categoria (D-011) e receita/despesa não tem contrapartida.
              categoriaId: null,
              contaContrapartidaId: null,
            })
          }
          aria-label={`Classificação de ${item.memo}`}
          className="w-full rounded-md border border-borda-forte bg-superficie px-2 py-1 text-xs disabled:bg-superficie-forte"
        >
          {classificacoesPossiveis(item.ehCredito).map((classificacao) => (
            <option key={classificacao} value={classificacao}>
              {ROTULO_CLASSIFICACAO_IMPORTACAO[classificacao]}
            </option>
          ))}
        </select>
      </td>

      <td className="px-3 py-2">
        {ehTransferencia ? (
          <select
            value={ajuste.contaContrapartidaId ?? ''}
            disabled={bloqueado}
            onChange={(evento) =>
              aoAlterar({ contaContrapartidaId: evento.target.value || null })
            }
            aria-label={`Outra conta da transferência de ${item.memo}`}
            className="w-full rounded-md border border-borda-forte bg-superficie px-2 py-1 text-xs disabled:bg-superficie-forte"
          >
            <option value="">
              {item.ehCredito ? 'De qual conta veio?' : 'Para qual conta foi?'}
            </option>
            {outrasContas.map((conta) => (
              <option key={conta.id} value={conta.id}>
                {conta.nome}
              </option>
            ))}
          </select>
        ) : (
          <select
            value={ajuste.categoriaId ?? ''}
            disabled={bloqueado}
            onChange={(evento) => aoAlterar({ categoriaId: evento.target.value || null })}
            aria-label={`Categoria de ${item.memo}`}
            className="w-full rounded-md border border-borda-forte bg-superficie px-2 py-1 text-xs disabled:bg-superficie-forte"
          >
            <option value="">Sem categoria</option>
            {categoriasDoTipo.map((categoria) => (
              <option key={categoria.id} value={categoria.id}>
                {categoria.nome}
              </option>
            ))}
          </select>
        )}
      </td>

      <td className="px-3 py-2">
        <Etiqueta tom={TOM_DA_SITUACAO[situacaoExibida]}>
          {ROTULO_SITUACAO_ITEM[situacaoExibida]}
        </Etiqueta>
      </td>
    </tr>
  )
}

function Indicador({ rotulo, valor, dica }: { rotulo: string; valor: string; dica?: string }) {
  return (
    <div>
      <p className="text-xs text-texto-suave">{rotulo}</p>
      <p className="mt-0.5 text-lg font-semibold text-texto-forte tabular">{valor}</p>
      {dica && <p className="text-xs text-texto-tenue">{dica}</p>}
    </div>
  )
}

function Aviso({ tom, children }: { tom: 'atencao' | 'neutro'; children: React.ReactNode }) {
  return (
    <p
      className={
        tom === 'atencao'
          ? 'rounded-lg bg-amber-50 px-3 py-2 text-xs text-amber-800 ring-1 ring-amber-200 dark:bg-amber-500/12 dark:text-amber-200 dark:ring-amber-500/30'
          : 'rounded-lg bg-superficie-suave px-3 py-2 text-xs text-texto ring-1 ring-borda'
      }
    >
      {children}
    </p>
  )
}
