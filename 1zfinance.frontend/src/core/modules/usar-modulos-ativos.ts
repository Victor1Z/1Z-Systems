import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { modulosApi, type ModuloUsuario } from './modulos-api'
import { filtrarModulosAtivos } from './registro'
import type { DefinicaoModulo, GrupoMenu } from './tipos'

export const chaveModulos = ['core', 'modulos'] as const

export function useModulosUsuario() {
  return useQuery({
    queryKey: chaveModulos,
    queryFn: modulosApi.listar,
    staleTime: 5 * 60 * 1000,
  })
}

interface ModulosAtivos {
  modulos: DefinicaoModulo[]
  menu: GrupoMenu[]
  carregando: boolean
}

/**
 * Cruza o registro estático do bundle com os módulos que o usuário ativou.
 * Um módulo presente no código mas inativo não gera rota nem item de menu.
 */
export function useModulosAtivos(): ModulosAtivos {
  const { data, isPending } = useModulosUsuario()

  return useMemo(() => {
    const codigosAtivos = (data ?? [])
      .filter((modulo: ModuloUsuario) => modulo.ativo)
      .map((modulo) => modulo.codigo)

    const modulos = filtrarModulosAtivos(codigosAtivos)

    const menu = modulos
      .flatMap((modulo) => modulo.menu)
      .sort((a, b) => a.ordem - b.ordem)

    return { modulos, menu, carregando: isPending }
  }, [data, isPending])
}
