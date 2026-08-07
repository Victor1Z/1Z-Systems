import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { useDebounce } from '@/shared/hooks/usar-debounce'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { intervaloDoMes, mesReferenciaAtual } from '@/shared/formatting/datas'
import { FiltrosTransacoes } from '../components/FiltrosTransacoes'
import { FormularioTransacao } from '../components/FormularioTransacao'
import { ModalLiquidacao } from '../components/ModalLiquidacao'
import { TabelaTransacoes } from '../components/TabelaTransacoes'
import {
  useCancelarTransacao,
  useEstornarTransacao,
  useReabrirTransacao,
  useTransacoes,
} from '../hooks/usar-transacoes'
import type { FiltrosTransacao, Transacao } from '../types'

function filtrosIniciais(): FiltrosTransacao {
  const { inicio, fim } = intervaloDoMes(mesReferenciaAtual())
  return { dataInicio: inicio, dataFim: fim, pagina: 1, tamanhoPagina: 25 }
}

export function PaginaTransacoes() {
  useTituloPagina('Transações')

  const [filtros, setFiltros] = useState<FiltrosTransacao>(filtrosIniciais)
  // O texto digitado espera o usuário parar antes de virar requisição.
  const textoAtrasado = useDebounce(filtros.texto ?? '', 400)

  const [formularioAberto, setFormularioAberto] = useState(false)
  const [emEdicao, setEmEdicao] = useState<Transacao | null>(null)
  const [aLiquidar, setALiquidar] = useState<Transacao | null>(null)

  const consulta = useTransacoes({ ...filtros, texto: textoAtrasado || undefined })
  const estornar = useEstornarTransacao()
  const cancelar = useCancelarTransacao()
  const reabrir = useReabrirTransacao()

  const pagina = consulta.data
  const transacoes = pagina?.itens ?? []

  function abrirNovo() {
    setEmEdicao(null)
    setFormularioAberto(true)
  }

  function abrirEdicao(transacao: Transacao) {
    setEmEdicao(transacao)
    setFormularioAberto(true)
  }

  return (
    <>
      <CabecalhoPagina
        titulo="Transações"
        descricao="Todas as ocorrências financeiras — únicas, recorrentes e parceladas."
        acoes={
          <Botao icone="mais" onClick={abrirNovo}>
            Novo lançamento
          </Botao>
        }
      />

      <FiltrosTransacoes
        filtros={filtros}
        aoAlterar={setFiltros}
        aoLimpar={() => setFiltros(filtrosIniciais())}
      />

      {!consulta.isPending && transacoes.length === 0 ? (
        <EstadoVazio
          icone="lista"
          titulo="Nenhum lançamento encontrado"
          descricao="Ajuste os filtros ou registre o primeiro lançamento do período."
        />
      ) : (
        <>
          <TabelaTransacoes
            transacoes={transacoes}
            carregando={consulta.isPending}
            aoEditar={abrirEdicao}
            aoLiquidar={setALiquidar}
            aoEstornar={(transacao) => estornar.mutate(transacao.id)}
            aoCancelar={(transacao) => cancelar.mutate({ id: transacao.id })}
            aoReabrir={(transacao) => reabrir.mutate(transacao.id)}
          />

          {pagina && pagina.totalPaginas > 1 && (
            <nav
              aria-label="Paginação"
              className="mt-4 flex items-center justify-between text-sm text-texto-suave"
            >
              <span>
                Página {pagina.pagina} de {pagina.totalPaginas} · {pagina.total} lançamento(s)
              </span>
              <div className="flex gap-2">
                <Botao
                  variante="secundario"
                  tamanho="pequeno"
                  disabled={pagina.pagina <= 1}
                  onClick={() => setFiltros({ ...filtros, pagina: pagina.pagina - 1 })}
                >
                  Anterior
                </Botao>
                <Botao
                  variante="secundario"
                  tamanho="pequeno"
                  disabled={pagina.pagina >= pagina.totalPaginas}
                  onClick={() => setFiltros({ ...filtros, pagina: pagina.pagina + 1 })}
                >
                  Próxima
                </Botao>
              </div>
            </nav>
          )}
        </>
      )}

      <FormularioTransacao
        aberto={formularioAberto}
        transacao={emEdicao}
        aoFechar={() => setFormularioAberto(false)}
      />

      <ModalLiquidacao transacao={aLiquidar} aoFechar={() => setALiquidar(null)} />
    </>
  )
}
