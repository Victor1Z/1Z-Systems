import { Suspense, useState } from 'react'
import { Outlet } from 'react-router-dom'
import { BarraLateral } from './BarraLateral'
import { CabecalhoTopo } from './CabecalhoTopo'
import { TelaCarregando } from '@/shared/components/TelaCarregando'

export function LayoutPrincipal() {
  const [menuAberto, setMenuAberto] = useState(false)

  return (
    <div className="min-h-screen bg-slate-50">
      <BarraLateral aberta={menuAberto} aoFechar={() => setMenuAberto(false)} />

      <div className="lg:pl-64">
        <CabecalhoTopo aoAbrirMenu={() => setMenuAberto(true)} />

        <main className="mx-auto max-w-7xl px-4 py-6 sm:px-6 lg:px-8">
          <Suspense fallback={<TelaCarregando modo="embutido" />}>
            <Outlet />
          </Suspense>
        </main>
      </div>
    </div>
  )
}
