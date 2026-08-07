import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { ContextoAutenticacao, type EstadoSessao } from './contexto'
import { keycloak, usuarioDoToken } from './keycloak'
import type { UsuarioAutenticado } from './tipos'

interface ProvedorAutenticacaoProps {
  children: ReactNode
}

/**
 * Inicializa o `keycloak-js` e expõe a sessão ao resto da aplicação.
 *
 * A diferença em relação ao provedor anterior é que ele não *cria* sessão nenhuma: entrar,
 * cadastrar e recuperar senha são telas do Keycloak, e o que sobra aqui é ler o resultado.
 */
export function ProvedorAutenticacao({ children }: ProvedorAutenticacaoProps) {
  const [usuario, setUsuario] = useState<UsuarioAutenticado | null>(null)
  const [estado, setEstado] = useState<EstadoSessao>('carregando')
  const queryClient = useQueryClient()
  const iniciado = useRef(false)

  useEffect(() => {
    // O React 18+ monta duas vezes em desenvolvimento (StrictMode), e `keycloak.init` não é
    // idempotente — a segunda chamada rejeita com "A 'Keycloak' instance can only be initialized
    // once". A guarda vive numa ref e não no estado justamente por precisar sobreviver ao
    // remount sem provocar renderização.
    if (iniciado.current) return
    iniciado.current = true

    keycloak
      .init({
        // `check-sso` e não `login-required`: o usuário anônimo precisa poder chegar ao app e ver
        // a tela de entrada. Quem exige autenticação é a RotaProtegida, rota a rota.
        onLoad: 'check-sso',
        pkceMethod: 'S256',
        // Sem iframe de verificação de sessão: ele depende de cookie de terceiros, que os
        // navegadores estão bloqueando. Quem detecta sessão morta é o `updateToken` da próxima
        // requisição, que é onde isso importa de verdade.
        checkLoginIframe: false,
        // Tira `code` e `state` da barra de endereços depois da troca — sem isso o F5 tentaria
        // reutilizar um código já consumido.
        responseMode: 'query',
      })
      .then((autenticado) => {
        setUsuario(autenticado ? usuarioDoToken() : null)
        setEstado(autenticado ? 'autenticado' : 'anonimo')
      })
      .catch(() => {
        // Keycloak fora do ar ou realm inacessível: o app entra como anônimo em vez de ficar
        // preso na tela de carregamento para sempre.
        setEstado('anonimo')
      })

    // A sessão pode morrer entre requisições (logout em outra aba, revogação pelo realm). Sem
    // este gancho o app continuaria mostrando o usuário logado até a próxima chamada falhar.
    keycloak.onAuthLogout = () => {
      setUsuario(null)
      setEstado('anonimo')
      queryClient.clear()
    }

    keycloak.onAuthRefreshSuccess = () => {
      setUsuario(usuarioDoToken())
    }
  }, [queryClient])

  const entrar = useCallback(() => {
    void keycloak.login({ redirectUri: window.location.origin + window.location.pathname })
  }, [])

  const cadastrar = useCallback(() => {
    void keycloak.register({ redirectUri: window.location.origin })
  }, [])

  const sair = useCallback(async () => {
    // Limpa o cache antes de sair: `logout` navega para fora da página, e dado de um usuário não
    // pode sobrar em memória para o próximo que entrar nesta aba.
    queryClient.clear()
    await keycloak.logout({ redirectUri: window.location.origin })
  }, [queryClient])

  const valor = useMemo(
    () => ({ usuario, estado, entrar, cadastrar, sair }),
    [usuario, estado, entrar, cadastrar, sair],
  )

  return <ContextoAutenticacao.Provider value={valor}>{children}</ContextoAutenticacao.Provider>
}
