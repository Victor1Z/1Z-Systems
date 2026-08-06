import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { ContextoNotificacoes, type Aviso } from './contexto'
import { PilhaDeAvisos } from './PilhaDeAvisos'

const DURACAO_MS = 5000

interface ProvedorNotificacoesProps {
  children: ReactNode
}

/**
 * Avisos efêmeros da interface (salvou, falhou, sessão expirou).
 * Não confundir com `CoreNotificacao`, que é a notificação persistida do
 * usuário — essa vive no sino do cabeçalho e vem da API.
 */
export function ProvedorNotificacoes({ children }: ProvedorNotificacoesProps) {
  const [avisos, setAvisos] = useState<Aviso[]>([])

  const descartar = useCallback((id: string) => {
    setAvisos((atuais) => atuais.filter((aviso) => aviso.id !== id))
  }, [])

  const notificar = useCallback(
    (aviso: Omit<Aviso, 'id'>) => {
      const id = crypto.randomUUID()
      setAvisos((atuais) => [...atuais, { ...aviso, id }])
      setTimeout(() => descartar(id), DURACAO_MS)
    },
    [descartar],
  )

  const valor = useMemo(() => ({ avisos, notificar, descartar }), [avisos, notificar, descartar])

  return (
    <ContextoNotificacoes.Provider value={valor}>
      {children}
      <PilhaDeAvisos avisos={avisos} aoDescartar={descartar} />
    </ContextoNotificacoes.Provider>
  )
}
