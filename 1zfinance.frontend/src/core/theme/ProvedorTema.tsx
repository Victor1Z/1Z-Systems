import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import {
  CONSULTA_ESCURA,
  ContextoTema,
  PREFERENCIAS,
  lerPreferenciaSalva,
  lerTemaDoSistema,
  salvarPreferencia,
  type PreferenciaTema,
} from './contexto'

interface ProvedorTemaProps {
  children: ReactNode
}

/**
 * Claro, escuro ou o que o sistema operacional pedir — `sistema` é o padrão de
 * quem nunca escolheu.
 *
 * O tema não é estado de servidor: ele precisa valer antes do primeiro pixel, e
 * por isso quem aplica a classe na primeira pintura é o script inline do
 * `index.html`. Este provedor assume o controle depois, mantém a classe em dia e
 * é a única porta de escrita da preferência.
 */
export function ProvedorTema({ children }: ProvedorTemaProps) {
  const [preferencia, setPreferencia] = useState<PreferenciaTema>(lerPreferenciaSalva)
  const [temaDoSistema, setTemaDoSistema] = useState(lerTemaDoSistema)

  // O sistema pode mudar com a aplicação aberta (agendamento noturno do SO), e
  // em `sistema` a tela precisa acompanhar sem recarregar.
  useEffect(() => {
    const consulta = window.matchMedia?.(CONSULTA_ESCURA)
    if (!consulta) return

    function aoMudar(evento: MediaQueryListEvent) {
      setTemaDoSistema(evento.matches ? 'escuro' : 'claro')
    }

    consulta.addEventListener('change', aoMudar)
    return () => consulta.removeEventListener('change', aoMudar)
  }, [])

  const temaEfetivo = preferencia === 'sistema' ? temaDoSistema : preferencia

  useEffect(() => {
    document.documentElement.classList.toggle('dark', temaEfetivo === 'escuro')
  }, [temaEfetivo])

  const definirPreferencia = useCallback((nova: PreferenciaTema) => {
    setPreferencia(nova)
    salvarPreferencia(nova)
  }, [])

  const alternar = useCallback(() => {
    setPreferencia((atual) => {
      const proxima = PREFERENCIAS[(PREFERENCIAS.indexOf(atual) + 1) % PREFERENCIAS.length]
      salvarPreferencia(proxima)
      return proxima
    })
  }, [])

  const valor = useMemo(
    () => ({ preferencia, temaEfetivo, definirPreferencia, alternar }),
    [preferencia, temaEfetivo, definirPreferencia, alternar],
  )

  return <ContextoTema.Provider value={valor}>{children}</ContextoTema.Provider>
}
