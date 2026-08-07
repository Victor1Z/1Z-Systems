import clsx from 'clsx'
import { NavLink } from 'react-router-dom'
import { useModulosAtivos } from '@/core/modules/usar-modulos-ativos'
import { usePermissoes } from '@/core/permissions/usar-permissoes'
import { Icone } from '@/shared/components/Icone'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { Marca } from './Marca'
import type { ItemMenu } from '@/core/modules/tipos'

const ITENS_FIXOS: ItemMenu[] = [{ rotulo: 'Início', para: '/inicio', icone: 'inicio', fim: true }]

interface BarraLateralProps {
  aberta: boolean
  aoFechar: () => void
}

export function BarraLateral({ aberta, aoFechar }: BarraLateralProps) {
  const { menu, carregando } = useModulosAtivos()
  const { pode } = usePermissoes()

  return (
    <>
      {aberta && (
        <div
          className="fixed inset-0 z-30 bg-sobreposicao lg:hidden"
          onClick={aoFechar}
          aria-hidden="true"
        />
      )}

      <nav
        aria-label="Navegação principal"
        className={clsx(
          'fixed inset-y-0 left-0 z-40 flex w-64 flex-col border-r border-borda bg-superficie transition-transform lg:translate-x-0',
          aberta ? 'translate-x-0' : '-translate-x-full',
        )}
      >
        <div className="flex h-14 items-center justify-between border-b border-borda-suave px-4">
          <Marca />
          <button
            type="button"
            onClick={aoFechar}
            aria-label="Fechar menu"
            className="rounded p-1 text-texto-tenue hover:bg-superficie-forte lg:hidden"
          >
            <Icone nome="x" tamanho={18} />
          </button>
        </div>

        <div className="flex-1 overflow-y-auto px-3 py-4">
          <ul className="flex flex-col gap-1">
            {ITENS_FIXOS.map((item) => (
              <li key={item.para}>
                <LinkDoMenu item={item} aoNavegar={aoFechar} />
              </li>
            ))}
          </ul>

          {/*
            Menu dinâmico: cada grupo vem de um módulo ativo. Módulo desativado
            não aparece — princípio arquitetural nº 5.
          */}
          {carregando ? (
            <div className="mt-6 flex flex-col gap-2 px-2">
              <Esqueleto className="h-3 w-20" />
              <Esqueleto className="h-8 w-full" />
              <Esqueleto className="h-8 w-full" />
            </div>
          ) : (
            menu.map((grupo) => (
              <div key={grupo.titulo} className="mt-6">
                <h2 className="px-3 pb-2 text-xs font-semibold tracking-wider text-texto-tenue uppercase">
                  {grupo.titulo}
                </h2>
                <ul className="flex flex-col gap-1">
                  {grupo.itens
                    .filter((item) => !item.permissao || pode(item.permissao))
                    .map((item) => (
                      <li key={item.para}>
                        <LinkDoMenu item={item} aoNavegar={aoFechar} />
                      </li>
                    ))}
                </ul>
              </div>
            ))
          )}
        </div>

        <div className="border-t border-borda-suave px-3 py-3">
          <LinkDoMenu
            item={{ rotulo: 'Configurações', para: '/configuracoes', icone: 'engrenagem' }}
            aoNavegar={aoFechar}
          />
        </div>
      </nav>
    </>
  )
}

function LinkDoMenu({ item, aoNavegar }: { item: ItemMenu; aoNavegar: () => void }) {
  return (
    <NavLink
      to={item.para}
      end={item.fim}
      onClick={aoNavegar}
      className={({ isActive }) =>
        clsx(
          'flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors',
          isActive
            ? 'bg-marca-realce text-marca-texto'
            : 'text-texto hover:bg-superficie-suave hover:text-texto-forte',
        )
      }
    >
      <Icone nome={item.icone} tamanho={18} />
      {item.rotulo}
    </NavLink>
  )
}
