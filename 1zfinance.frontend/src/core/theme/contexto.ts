import { createContext } from 'react'

/** O que o usuário escolheu. `sistema` delega ao sistema operacional. */
export type PreferenciaTema = 'claro' | 'escuro' | 'sistema'

/** O que está de fato pintado na tela — `sistema` já resolvido. */
export type TemaEfetivo = 'claro' | 'escuro'

export interface ValorContextoTema {
  preferencia: PreferenciaTema
  temaEfetivo: TemaEfetivo
  definirPreferencia: (preferencia: PreferenciaTema) => void
  /** Avança no ciclo `sistema → claro → escuro → sistema`. */
  alternar: () => void
}

export const ContextoTema = createContext<ValorContextoTema | null>(null)

/** Compartilhada com o script de primeira pintura no `index.html`. */
export const CHAVE_TEMA = '1z:tema'

export const CONSULTA_ESCURA = '(prefers-color-scheme: dark)'

export const PREFERENCIAS: PreferenciaTema[] = ['sistema', 'claro', 'escuro']

function ehPreferencia(valor: unknown): valor is PreferenciaTema {
  return valor === 'claro' || valor === 'escuro' || valor === 'sistema'
}

/**
 * `localStorage` pode lançar (navegação privada, cookies bloqueados) — a
 * aplicação não pode cair por causa de uma preferência de cor.
 */
export function lerPreferenciaSalva(): PreferenciaTema {
  try {
    const salva = localStorage.getItem(CHAVE_TEMA)
    return ehPreferencia(salva) ? salva : 'sistema'
  } catch {
    return 'sistema'
  }
}

export function salvarPreferencia(preferencia: PreferenciaTema) {
  try {
    localStorage.setItem(CHAVE_TEMA, preferencia)
  } catch {
    // Sem persistência: a escolha vale só para esta aba.
  }
}

/** `matchMedia` não existe em todo ambiente (jsdom antigo, SSR). Claro é o padrão. */
export function lerTemaDoSistema(): TemaEfetivo {
  return window.matchMedia?.(CONSULTA_ESCURA).matches ? 'escuro' : 'claro'
}
