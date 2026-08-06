import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { App } from '@/app/App'
import { configuracao } from '@/app/configuration'
import '@/assets/estilos/globais.css'

const raiz = document.getElementById('root')

if (!raiz) {
  throw new Error('Elemento #root não encontrado no index.html')
}

async function iniciar() {
  // Enquanto o backend não existe, um adaptador responde no lugar da rede.
  // O import é dinâmico para que o mock não entre no bundle de produção.
  if (configuracao.api.usarMock) {
    const { instalarAdaptadorMock } = await import('@/core/api/mock/adaptador-mock')
    instalarAdaptadorMock()
    console.info('[1Z] Modo simulado ativo — entre com qualquer e-mail e senha.')
  }

  createRoot(raiz!).render(
    <StrictMode>
      <App />
    </StrictMode>,
  )
}

void iniciar()
