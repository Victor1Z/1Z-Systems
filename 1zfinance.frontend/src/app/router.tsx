import { createBrowserRouter, Navigate, type RouteObject } from 'react-router-dom'
import { LayoutPrincipal } from '@/core/layout/LayoutPrincipal'
import { RotaProtegida } from '@/core/auth/RotaProtegida'
import { PaginaInicio } from '@/core/layout/paginas/PaginaInicio'
import { PaginaConfiguracoes } from '@/core/layout/paginas/PaginaConfiguracoes'
import { PaginaNaoEncontrada } from '@/core/layout/paginas/PaginaNaoEncontrada'
import { GuardaModulo } from '@/core/modules/GuardaModulo'
import { listarModulosRegistrados } from '@/core/modules/registro'

/**
 * As rotas de módulo são montadas a partir do registro (`core/modules/registro.ts`).
 * O roteador é construído uma vez; a checagem de módulo ativo é feita em tempo de
 * navegação por `GuardaModulo`, porque depende de dados do usuário autenticado.
 */
function rotasDosModulos(): RouteObject[] {
  return listarModulosRegistrados().map((modulo) => ({
    path: modulo.caminhoBase,
    element: <GuardaModulo codigo={modulo.codigo} nome={modulo.nome} />,
    children: modulo.rotas,
  }))
}

/**
 * Não há rota pública de autenticação: login, cadastro e recuperação de senha são telas do
 * Keycloak, servidas por ele com o tema do 1Z Systems. O roteador só conhece o app autenticado.
 */
export function criarRoteador() {
  return createBrowserRouter([
    {
      element: <RotaProtegida />,
      children: [
        {
          element: <LayoutPrincipal />,
          children: [
            { index: true, element: <Navigate to="/inicio" replace /> },
            { path: '/inicio', element: <PaginaInicio /> },
            { path: '/configuracoes', element: <PaginaConfiguracoes /> },
            ...rotasDosModulos(),
          ],
        },
      ],
    },
    { path: '*', element: <PaginaNaoEncontrada /> },
  ])
}
