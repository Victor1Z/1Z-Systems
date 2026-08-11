import type { ComponentType } from 'react'
import type { RouteObject } from 'react-router-dom'

/**
 * Contrato de registro de módulo — princípio arquitetural nº 5:
 * "o frontend carrega menus e páginas conforme os módulos ativos".
 *
 * Um módulo declara aqui tudo o que a plataforma precisa saber sobre ele.
 * O núcleo nunca importa nada de dentro de `modules/<x>/` fora deste contrato.
 */
export interface DefinicaoModulo {
  /** Código estável, igual ao `CoreModulo.Codigo` do backend. Ex.: `finance`. */
  codigo: CodigoModulo
  /** Nome de exibição. Ex.: `1Z Finance`. */
  nome: string
  descricao: string
  versao: string
  /** Segmento raiz das rotas do módulo. Ex.: `finance` → `/finance/...`. */
  caminhoBase: string
  /** Rotas montadas dentro do layout principal, relativas a `caminhoBase`. */
  rotas: RouteObject[]
  /** Itens que o módulo publica no menu lateral. */
  menu: GrupoMenu[]
  /** Widgets oferecidos ao dashboard geral. */
  widgets?: WidgetDashboard[]
  /**
   * Permissões no padrão `<modulo>.<entidade>.<acao>` que o módulo publica.
   *
   * Só o **código** vive aqui. A qual perfil de acesso cada um pertence é decisão do backend
   * (`ManifestoDoFinance.Permissoes`), e não se espelha neste arquivo: o frontend nunca autoriza
   * nada — ele recebe de `GET /core/permissoes` a lista já resolvida e a usa para esconder botão.
   */
  permissoes?: string[]
}

export type CodigoModulo =
  | 'finance'
  // `carteira` e não `assets`: o schema do backend é `carteira.*` e o código do
  // módulo precisa ser a mesma string dos dois lados — é por ele que o menu
  // dinâmico casa com `CoreModulo.Codigo`.
  | 'carteira'
  | 'tasks'
  | 'calendar'
  | 'goals'
  | 'habits'
  | 'notes'
  | 'documents'
  | 'assets'

export interface GrupoMenu {
  /** Seção do menu lateral. Ver [[01 - Arquitetura Modular]] §Menu dinâmico. */
  titulo: string
  ordem: number
  itens: ItemMenu[]
}

export interface ItemMenu {
  rotulo: string
  /** Caminho absoluto. Ex.: `/finance/transacoes`. */
  para: string
  icone: NomeIcone
  /** Marca o item como ativo apenas na correspondência exata do caminho. */
  fim?: boolean
  permissao?: string
}

export interface WidgetDashboard {
  id: string
  titulo: string
  /** Largura em colunas de uma grade de 12. */
  colunas: 3 | 4 | 6 | 12
  ordem: number
  componente: ComponentType
}

export type NomeIcone =
  | 'inicio'
  | 'carteira'
  | 'lista'
  | 'banco'
  | 'etiqueta'
  | 'repetir'
  | 'grafico'
  | 'engrenagem'
  | 'sino'
  | 'sair'
  | 'mais'
  | 'seta-direita'
  | 'seta-baixo'
  | 'alerta'
  | 'check'
  | 'x'
  | 'menu'
  | 'busca'
  | 'importar'
  | 'sol'
  | 'lua'
  | 'monitor'
