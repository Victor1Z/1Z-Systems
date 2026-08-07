import { useState } from 'react'
import { useAutenticacao } from '@/core/auth/usar-auth'
import { BotaoTema } from '@/core/theme/BotaoTema'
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
    <header className="sticky top-0 z-20 flex h-14 items-center gap-3 border-b border-borda bg-superficie/90 px-4 backdrop-blur sm:px-6 lg:px-8">
      <button
        type="button"
        onClick={aoAbrirMenu}
        aria-label="Abrir menu"
        className="rounded-lg p-2 text-texto-suave hover:bg-superficie-forte lg:hidden"
      >
        <Icone nome="menu" />
      </button>

      <div className="flex-1" />

      <BotaoTema />

      <button
        type="button"
        aria-label="Notificações"
        className="rounded-lg p-2 text-texto-suave hover:bg-superficie-forte"
      >
        <Icone nome="sino" />
      </button>

      <div className="relative">
        <button
          type="button"
          onClick={() => setMenuUsuarioAberto((aberto) => !aberto)}
          aria-expanded={menuUsuarioAberto}
          aria-haspopup="menu"
          className="flex items-center gap-2 rounded-lg py-1 pr-2 pl-1 hover:bg-superficie-forte"
        >
          <span className="flex size-8 items-center justify-center rounded-full bg-marca-realce text-xs font-semibold text-marca-texto">
            {iniciais(usuario?.nome)}
          </span>
          <span className="hidden text-sm font-medium text-texto sm:block">
            {primeiroNome(usuario?.nome)}
          </span>
          <Icone nome="seta-baixo" tamanho={16} className="text-texto-tenue" />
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
              className="absolute right-0 z-20 mt-1 w-56 rounded-lg border border-borda bg-superficie py-1 shadow-lg"
            >
              <div className="border-b border-borda-suave px-3 py-2">
                <p className="truncate text-sm font-medium text-texto-forte">{usuario?.nome}</p>
                <p className="truncate text-xs text-texto-suave">{usuario?.email}</p>
              </div>
              <button
                type="button"
                role="menuitem"
                onClick={encerrarSessao}
                className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-texto hover:bg-superficie-suave"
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
