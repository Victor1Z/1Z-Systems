import { useState } from 'react'
import { useAutenticacao } from '@/core/auth/usar-auth'
import { Icone } from '@/shared/components/Icone'

interface CabecalhoTopoProps {
  aoAbrirMenu: () => void
}

export function CabecalhoTopo({ aoAbrirMenu }: CabecalhoTopoProps) {
  const { usuario, sair } = useAutenticacao()
  const [menuUsuarioAberto, setMenuUsuarioAberto] = useState(false)

  async function encerrarSessao() {
    setMenuUsuarioAberto(false)
    // Sem navegação depois: `sair` encerra a sessão no Keycloak e o próprio Keycloak devolve o
    // navegador para a raiz da aplicação. Um `navegar` aqui competiria com esse redirecionamento.
    await sair()
  }

  return (
    <header className="sticky top-0 z-20 flex h-14 items-center gap-3 border-b border-slate-200 bg-white/90 px-4 backdrop-blur sm:px-6 lg:px-8">
      <button
        type="button"
        onClick={aoAbrirMenu}
        aria-label="Abrir menu"
        className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 lg:hidden"
      >
        <Icone nome="menu" />
      </button>

      <div className="flex-1" />

      <button
        type="button"
        aria-label="Notificações"
        className="rounded-lg p-2 text-slate-500 hover:bg-slate-100"
      >
        <Icone nome="sino" />
      </button>

      <div className="relative">
        <button
          type="button"
          onClick={() => setMenuUsuarioAberto((aberto) => !aberto)}
          aria-expanded={menuUsuarioAberto}
          aria-haspopup="menu"
          className="flex items-center gap-2 rounded-lg py-1 pr-2 pl-1 hover:bg-slate-100"
        >
          <span className="flex size-8 items-center justify-center rounded-full bg-marca-100 text-xs font-semibold text-marca-800">
            {iniciais(usuario?.nome)}
          </span>
          <span className="hidden text-sm font-medium text-slate-700 sm:block">
            {primeiroNome(usuario?.nome)}
          </span>
          <Icone nome="seta-baixo" tamanho={16} className="text-slate-400" />
        </button>

        {menuUsuarioAberto && (
          <>
            <div
              className="fixed inset-0 z-10"
              onClick={() => setMenuUsuarioAberto(false)}
              aria-hidden="true"
            />
            <div
              role="menu"
              className="absolute right-0 z-20 mt-1 w-56 rounded-lg border border-slate-200 bg-white py-1 shadow-lg"
            >
              <div className="border-b border-slate-100 px-3 py-2">
                <p className="truncate text-sm font-medium text-slate-900">{usuario?.nome}</p>
                <p className="truncate text-xs text-slate-500">{usuario?.email}</p>
              </div>
              <button
                type="button"
                role="menuitem"
                onClick={encerrarSessao}
                className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-slate-600 hover:bg-slate-50"
              >
                <Icone nome="sair" tamanho={16} />
                Sair
              </button>
            </div>
          </>
        )}
      </div>
    </header>
  )
}

function iniciais(nome: string | undefined): string {
  if (!nome) return '?'
  const partes = nome.trim().split(/\s+/)
  const primeira = partes[0]?.[0] ?? ''
  const ultima = partes.length > 1 ? (partes[partes.length - 1][0] ?? '') : ''
  return (primeira + ultima).toUpperCase()
}

function primeiroNome(nome: string | undefined): string {
  return nome?.trim().split(/\s+/)[0] ?? ''
}
