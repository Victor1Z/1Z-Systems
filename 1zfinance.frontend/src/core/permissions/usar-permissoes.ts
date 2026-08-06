import { useCallback } from 'react'
import { useQuery } from '@tanstack/react-query'
import { clienteHttp } from '@/core/api/cliente-http'
import { useAutenticacao } from '@/core/auth/usar-auth'

/**
 * Permissões no padrão `<modulo>.<entidade>.<acao>` — ver
 * [[01 - Arquitetura Modular]] §Permissões.
 *
 * Na v1 (uso individual) o usuário tem tudo; a estrutura já existe porque os
 * cenários de conta familiar, contador e somente-leitura estão previstos.
 * Esconder um botão aqui é ergonomia: quem autoriza de verdade é o backend.
 */
export function usePermissoes() {
  const { estado } = useAutenticacao()

  const consulta = useQuery({
    queryKey: ['core', 'permissoes'],
    queryFn: () => clienteHttp.get<string[]>('/core/permissoes'),
    enabled: estado === 'autenticado',
    staleTime: 10 * 60 * 1000,
  })

  const codigos = consulta.data ?? []

  const pode = useCallback(
    (permissao: string) => codigos.length === 0 || codigos.includes(permissao),
    [codigos],
  )

  return { pode, codigos, carregando: consulta.isPending }
}
