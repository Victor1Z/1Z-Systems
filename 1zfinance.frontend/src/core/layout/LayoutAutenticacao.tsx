import { Navigate, Outlet } from 'react-router-dom'
import { configuracao } from '@/app/configuration'
import { useAutenticacao } from '@/core/auth/usar-auth'
import { TelaCarregando } from '@/shared/components/TelaCarregando'
import { Marca } from './Marca'

/** Moldura das telas públicas: login, cadastro e recuperação de senha. */
export function LayoutAutenticacao() {
  const { estado } = useAutenticacao()

  if (estado === 'carregando') {
    return <TelaCarregando mensagem="Verificando sessão…" />
  }

  if (estado === 'autenticado') {
    return <Navigate to="/inicio" replace />
  }

  return (
    <div className="grid min-h-screen lg:grid-cols-2">
      <div className="flex items-center justify-center px-6 py-12">
        <div className="w-full max-w-sm">
          <Marca className="mb-8" />
          <Outlet />
        </div>
      </div>

      <aside className="hidden flex-col justify-between bg-marca-800 px-12 py-14 text-marca-50 lg:flex">
        <p className="text-sm text-marca-200">{configuracao.produto.nome}</p>
        <div>
          <h2 className="text-3xl leading-tight font-semibold text-balance">
            {configuracao.produto.assinatura}
          </h2>
          <p className="mt-4 max-w-md text-sm text-marca-100/80">
            Finanças, tarefas, metas e hábitos em uma plataforma modular. Você ativa apenas o que
            for usar — começando pelo 1Z Finance.
          </p>
        </div>
        <ul className="flex flex-col gap-2 text-sm text-marca-100/70">
          <li>· Receitas, despesas, recorrências e parcelamentos</li>
          <li>· Fluxo de caixa previsto e realizado</li>
          <li>· Relatórios por categoria, conta e período</li>
        </ul>
      </aside>
    </div>
  )
}
