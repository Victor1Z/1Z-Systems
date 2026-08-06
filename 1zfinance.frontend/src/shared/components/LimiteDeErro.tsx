import { Component, type ErrorInfo, type ReactNode } from 'react'

interface LimiteDeErroProps {
  children: ReactNode
}

interface LimiteDeErroState {
  erro: Error | null
}

/**
 * Último anteparo da aplicação. React só oferece captura de erro de render via
 * class component — é o único lugar do projeto que usa essa forma.
 */
export class LimiteDeErro extends Component<LimiteDeErroProps, LimiteDeErroState> {
  state: LimiteDeErroState = { erro: null }

  static getDerivedStateFromError(erro: Error): LimiteDeErroState {
    return { erro }
  }

  componentDidCatch(erro: Error, info: ErrorInfo) {
    // TODO: enviar ao serviço de observabilidade quando existir.
    console.error('Falha não tratada na interface:', erro, info.componentStack)
  }

  render() {
    if (!this.state.erro) {
      return this.props.children
    }

    return (
      <div className="flex min-h-screen flex-col items-center justify-center gap-4 bg-slate-50 px-6 text-center">
        <h1 className="text-lg font-semibold text-slate-900">Algo saiu errado</h1>
        <p className="max-w-md text-sm text-slate-600">
          A tela não pôde ser carregada. Recarregue a página; se o problema continuar, o erro está
          registrado no console do navegador.
        </p>
        <pre className="max-w-lg overflow-x-auto rounded-lg bg-slate-100 p-3 text-left text-xs text-slate-600">
          {this.state.erro.message}
        </pre>
        <button
          type="button"
          onClick={() => window.location.reload()}
          className="rounded-lg bg-marca-700 px-4 py-2 text-sm font-medium text-white hover:bg-marca-800"
        >
          Recarregar
        </button>
      </div>
    )
  }
}
