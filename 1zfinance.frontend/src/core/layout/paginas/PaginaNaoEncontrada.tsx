import { Link } from 'react-router-dom'

export function PaginaNaoEncontrada() {
  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-3 bg-fundo px-6 text-center">
      <p className="text-sm font-semibold text-marca-texto">404</p>
      <h1 className="text-2xl font-semibold text-texto-forte">Página não encontrada</h1>
      <p className="max-w-md text-sm text-texto-suave">
        O endereço acessado não existe ou pertence a um módulo que você não ativou.
      </p>
      <Link
        to="/inicio"
        className="mt-2 rounded-lg bg-marca-700 px-4 py-2 text-sm font-medium text-white hover:bg-marca-800"
      >
        Voltar ao início
      </Link>
    </div>
  )
}
