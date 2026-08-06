import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import {
  definirAccessToken,
  limparAccessToken,
  registrarAoLimparToken,
} from './armazenamento-token'
import { authApi } from './auth-api'
import { ContextoAutenticacao, type EstadoSessao } from './contexto'
import type { CredenciaisLogin, DadosCadastro, UsuarioAutenticado } from './tipos'

interface ProvedorAutenticacaoProps {
  children: ReactNode
}

export function ProvedorAutenticacao({ children }: ProvedorAutenticacaoProps) {
  const [usuario, setUsuario] = useState<UsuarioAutenticado | null>(null)
  const [estado, setEstado] = useState<EstadoSessao>('carregando')
  const queryClient = useQueryClient()
  const montado = useRef(true)

  const encerrarLocalmente = useCallback(() => {
    setUsuario(null)
    setEstado('anonimo')
    queryClient.clear()
  }, [queryClient])

  // O interceptor derruba a sessão quando a renovação falha; o contexto precisa saber.
  useEffect(() => {
    registrarAoLimparToken(() => {
      if (montado.current) {
        encerrarLocalmente()
      }
    })
    return () => {
      registrarAoLimparToken(null)
    }
  }, [encerrarLocalmente])

  useEffect(() => {
    montado.current = true

    // Recarregar a página perde o access token (que só existe em memória).
    // O cookie HttpOnly de refresh permite reconstruir a sessão sem novo login.
    authApi
      .renovar()
      .then((sessao) => {
        if (!montado.current) return
        definirAccessToken(sessao.accessToken)
        setUsuario(sessao.usuario)
        setEstado('autenticado')
      })
      .catch(() => {
        if (!montado.current) return
        setEstado('anonimo')
      })

    return () => {
      montado.current = false
    }
  }, [])

  const entrar = useCallback(async (credenciais: CredenciaisLogin) => {
    const sessao = await authApi.entrar(credenciais)
    definirAccessToken(sessao.accessToken)
    setUsuario(sessao.usuario)
    setEstado('autenticado')
  }, [])

  const cadastrar = useCallback(async (dados: DadosCadastro) => {
    const sessao = await authApi.cadastrar(dados)
    definirAccessToken(sessao.accessToken)
    setUsuario(sessao.usuario)
    setEstado('autenticado')
  }, [])

  const sair = useCallback(async () => {
    try {
      await authApi.sair()
    } finally {
      // Mesmo que a revogação no servidor falhe, a sessão local termina aqui.
      limparAccessToken()
      encerrarLocalmente()
    }
  }, [encerrarLocalmente])

  const valor = useMemo(
    () => ({ usuario, estado, entrar, cadastrar, sair }),
    [usuario, estado, entrar, cadastrar, sair],
  )

  return <ContextoAutenticacao.Provider value={valor}>{children}</ContextoAutenticacao.Provider>
}
