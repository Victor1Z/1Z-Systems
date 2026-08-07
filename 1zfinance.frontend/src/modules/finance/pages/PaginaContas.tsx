import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CorpoCartao } from '@/shared/components/Cartao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarData } from '@/shared/formatting/datas'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { FormularioConta } from '../components/FormularioConta'
import { ValorMonetario } from '../components/ValorMonetario'
import { useContas, useSaldoConta } from '../hooks/usar-contas'
import { ROTULO_TIPO_CONTA } from '../utils/rotulos'
import type { Conta } from '../types'

export function PaginaContas() {
  useTituloPagina('Contas')
  const { data: contas, isPending } = useContas()
  const [formularioAberto, setFormularioAberto] = useState(false)
  const [emEdicao, setEmEdicao] = useState<Conta | null>(null)

  function abrir(conta: Conta | null) {
    setEmEdicao(conta)
    setFormularioAberto(true)
  }

  return (
    <>
      <CabecalhoPagina
        titulo="Contas"
        descricao="Onde o dinheiro entra e sai. O saldo é sempre calculado, nunca digitado."
        acoes={
          <Botao icone="mais" onClick={() => abrir(null)}>
            Nova conta
          </Botao>
        }
      />

      {isPending ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 3 }, (_, indice) => (
            <Esqueleto key={indice} className="h-36 w-full rounded-xl" />
          ))}
        </div>
      ) : (contas ?? []).length === 0 ? (
        <EstadoVazio
          icone="banco"
          titulo="Nenhuma conta cadastrada"
          descricao="Cadastre sua primeira conta para começar a registrar lançamentos."
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {(contas ?? []).map((conta) => (
            <CartaoConta key={conta.id} conta={conta} aoEditar={() => abrir(conta)} />
          ))}
        </div>
      )}

      <FormularioConta
        aberto={formularioAberto}
        conta={emEdicao}
        aoFechar={() => setFormularioAberto(false)}
      />
    </>
  )
}

function CartaoConta({ conta, aoEditar }: { conta: Conta; aoEditar: () => void }) {
  const { data: saldo, isPending } = useSaldoConta(conta.id)

  return (
    <Cartao>
      <CorpoCartao className="flex h-full flex-col">
        <div className="flex items-start justify-between gap-2">
          <div className="min-w-0">
            <h2 className="truncate text-sm font-semibold text-texto-forte">{conta.nome}</h2>
            <p className="mt-0.5 text-xs text-texto-suave">
              {ROTULO_TIPO_CONTA[conta.tipoConta]}
              {conta.instituicao ? ` · ${conta.instituicao}` : ''}
            </p>
          </div>
          {!conta.ativa && <Etiqueta tom="neutro">Inativa</Etiqueta>}
        </div>

        <div className="mt-4 flex-1">
          <p className="text-xs text-texto-suave">Saldo atual</p>
          {isPending ? (
            <Esqueleto className="mt-1 h-7 w-28" />
          ) : (
            <ValorMonetario valor={saldo?.saldoAtual} tamanho="grande" colorirPorSinal />
          )}

          {/* Projetado inclui previstos e pendentes — nunca é o saldo atual. */}
          <p className="mt-2 text-xs text-texto-suave">
            Projetado: <ValorMonetario valor={saldo?.saldoProjetado} tamanho="pequeno" />
          </p>
        </div>

        <div className="mt-4 flex items-center justify-between border-t border-borda-suave pt-3">
          <span className="text-xs text-texto-tenue">
            Desde {formatarData(conta.dataSaldoInicial)}
          </span>
          <Botao variante="discreto" tamanho="pequeno" onClick={aoEditar}>
            Editar
          </Botao>
        </div>
      </CorpoCartao>
    </Cartao>
  )
}
