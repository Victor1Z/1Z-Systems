import { createBrowserRouter, Navigate, type RouteObject } from 'react-router-dom'
import { LayoutPrincipal } from '@/core/layout/LayoutPrincipal'
import { LayoutAutenticacao } from '@/core/layout/LayoutAutenticacao'
import { RotaProtegida } from '@/core/auth/RotaProtegida'
import { PaginaLogin } from '@/core/auth/paginas/PaginaLogin'
import { PaginaCadastro } from '@/core/auth/paginas/PaginaCadastro'
import { PaginaRecuperarSenha } from '@/core/auth/paginas/PaginaRecuperarSenha'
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

export function criarRoteador() {
  return createBrowserRouter([
    {
      element: <LayoutAutenticacao />,
      children: [
        { path: '/login', element: <PaginaLogin /> },
        { path: '/cadastro', element: <PaginaCadastro /> },
        { path: '/recuperar-senha', element: <PaginaRecuperarSenha /> },
      ],
    },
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
