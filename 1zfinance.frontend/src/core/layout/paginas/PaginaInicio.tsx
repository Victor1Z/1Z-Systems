import clsx from 'clsx'
import { useAutenticacao } from '@/core/auth/usar-auth'
import { useModulosAtivos } from '@/core/modules/usar-modulos-ativos'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { TelaCarregando } from '@/shared/components/TelaCarregando'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import type { WidgetDashboard } from '@/core/modules/tipos'

const COLUNAS: Record<WidgetDashboard['colunas'], string> = {
  3: 'lg:col-span-3',
  4: 'lg:col-span-4',
  6: 'lg:col-span-6',
  12: 'lg:col-span-12',
}

/**
 * Dashboard geral — montado por widgets que cada módulo fornece
 * ([[00 - Visão Geral]] §Dashboard). O núcleo não sabe o que cada widget mostra;
 * apenas os posiciona na grade.
 */
export function PaginaInicio() {
  useTituloPagina('Início')
  const { usuario } = useAutenticacao()
  const { modulos, carregando } = useModulosAtivos()

  if (carregando) {
    return <TelaCarregando modo="embutido" mensagem="Montando seu painel…" />
  }

  const widgets = modulos
    .flatMap((modulo) => modulo.widgets ?? [])
    .sort((a, b) => a.ordem - b.ordem)

  return (
    <>
      <CabecalhoPagina
        titulo={`Olá, ${usuario?.nome.split(' ')[0] ?? ''}`}
        descricao="Resumo do que precisa da sua atenção agora."
      />

      {widgets.length === 0 ? (
        <EstadoVazio
          icone="engrenagem"
          titulo="Nenhum módulo ativo"
          descricao="Ative um módulo para começar a ver informações aqui."
          acao={{ rotulo: 'Ativar módulos', para: '/configuracoes' }}
        />
      ) : (
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
          {widgets.map((widget) => (
            <div key={widget.id} className={clsx(COLUNAS[widget.colunas])}>
              <widget.componente />
            </div>
          ))}
        </div>
      )}
    </>
  )
}
