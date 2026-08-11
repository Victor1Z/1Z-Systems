import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CorpoCartao } from '@/shared/components/Cartao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { FormularioCarteira } from '../components/FormularioCarteira'
import {
  useCarteiras,
  useExcluirCarteira,
  useSelecionarCarteira,
} from '../hooks/usar-carteiras'
import type { Carteira } from '../types'

export function PaginaCarteiras() {
  useTituloPagina('Carteiras')

  const { data: carteiras, isPending } = useCarteiras()
  const selecionar = useSelecionarCarteira()
  const excluir = useExcluirCarteira()

  const [formularioAberto, setFormularioAberto] = useState(false)
  const [emEdicao, setEmEdicao] = useState<Carteira | null>(null)

  function abrir(carteira: Carteira | null) {
    setEmEdicao(carteira)
    setFormularioAberto(true)
  }

  return (
    <>
      <CabecalhoPagina
        titulo="Carteiras"
        descricao="Cada carteira tem seus próprios ativos e movimentações, isolados das demais."
        acoes={
          <Botao icone="mais" onClick={() => abrir(null)}>
            Nova carteira
          </Botao>
        }
      />

      {isPending ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 3 }, (_, indice) => (
            <Esqueleto key={indice} className="h-32 w-full rounded-xl" />
          ))}
        </div>
      ) : (carteiras ?? []).length === 0 ? (
        <EstadoVazio
          icone="carteira"
          titulo="Nenhuma carteira cadastrada"
          descricao="Crie a primeira para começar a registrar investimentos."
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {(carteiras ?? []).map((carteira) => (
            <Cartao key={carteira.id}>
              <CorpoCartao className="flex h-full flex-col">
                <div className="flex items-start justify-between gap-2">
                  <div className="min-w-0">
                    <h2 className="truncate text-sm font-semibold text-texto-forte">
                      {carteira.nome}
                    </h2>
                    {carteira.descricao && (
                      <p className="mt-0.5 text-xs text-texto-suave">{carteira.descricao}</p>
                    )}
                  </div>
                  <div className="flex shrink-0 gap-1">
                    {carteira.selecionada && <Etiqueta tom="informativo">Ativa</Etiqueta>}
                    {!carteira.ativa && <Etiqueta tom="neutro">Encerrada</Etiqueta>}
                  </div>
                </div>

                <div className="mt-6 flex items-center justify-between border-t border-borda-suave pt-3">
                  <div className="flex gap-1">
                    <Botao variante="discreto" tamanho="pequeno" onClick={() => abrir(carteira)}>
                      Editar
                    </Botao>
                    {/* Com movimentações, o backend encerra em vez de apagar — o
                        histórico de custo é o que dá sentido ao módulo. */}
                    <Botao
                      variante="discreto"
                      tamanho="pequeno"
                      disabled={excluir.isPending}
                      onClick={() => excluir.mutate(carteira.id)}
                    >
                      Excluir
                    </Botao>
                  </div>

                  {carteira.ativa && !carteira.selecionada && (
                    <Botao
                      variante="secundario"
                      tamanho="pequeno"
                      disabled={selecionar.isPending}
                      onClick={() => selecionar.mutate(carteira.id)}
                    >
                      Selecionar
                    </Botao>
                  )}
                </div>
              </CorpoCartao>
            </Cartao>
          ))}
        </div>
      )}

      <FormularioCarteira
        aberto={formularioAberto}
        carteira={emEdicao}
        aoFechar={() => setFormularioAberto(false)}
      />
    </>
  )
}
