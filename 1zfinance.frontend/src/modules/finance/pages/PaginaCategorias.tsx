import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { useCategoriasEmArvore } from '../hooks/usar-categorias'
import type { CategoriaEmArvore } from '../types'

export function PaginaCategorias() {
  useTituloPagina('Categorias')

  const despesas = useCategoriasEmArvore('Despesa')
  const receitas = useCategoriasEmArvore('Receita')

  return (
    <>
      <CabecalhoPagina
        titulo="Categorias"
        descricao="Categoria de receita não pode ser usada em despesa — por isso as duas listas são separadas."
      />

      <div className="grid gap-4 lg:grid-cols-2">
        <Cartao>
          <CabecalhoCartao titulo="Despesas" />
          <CorpoCartao>
            <ListaCategorias arvore={despesas.arvore} carregando={despesas.isPending} />
          </CorpoCartao>
        </Cartao>

        <Cartao>
          <CabecalhoCartao titulo="Receitas" />
          <CorpoCartao>
            <ListaCategorias arvore={receitas.arvore} carregando={receitas.isPending} />
          </CorpoCartao>
        </Cartao>
      </div>
    </>
  )
}

interface ListaCategoriasProps {
  arvore: CategoriaEmArvore[]
  carregando: boolean
  nivel?: number
}

function ListaCategorias({ arvore, carregando, nivel = 0 }: ListaCategoriasProps) {
  if (carregando) {
    return (
      <div className="flex flex-col gap-2">
        {Array.from({ length: 4 }, (_, indice) => (
          <Esqueleto key={indice} className="h-8 w-full" />
        ))}
      </div>
    )
  }

  if (arvore.length === 0) {
    return <p className="py-6 text-center text-sm text-slate-500">Nenhuma categoria.</p>
  }

  return (
    <ul className={nivel > 0 ? 'ml-5 border-l border-slate-100 pl-3' : undefined}>
      {arvore.map((categoria) => (
        <li key={categoria.id} className="py-1">
          <div className="flex items-center gap-2">
            <span
              className="size-2.5 shrink-0 rounded-full"
              style={{ backgroundColor: categoria.cor }}
              aria-hidden="true"
            />
            <span className="text-sm text-slate-700">{categoria.nome}</span>
            {!categoria.ativa && <Etiqueta tom="neutro">Inativa</Etiqueta>}
          </div>

          {/* Hierarquia via CategoriaPaiId — Alimentação → Supermercado, Delivery… */}
          {categoria.filhas.length > 0 && (
            <ListaCategorias arvore={categoria.filhas} carregando={false} nivel={nivel + 1} />
          )}
        </li>
      ))}
    </ul>
  )
}
