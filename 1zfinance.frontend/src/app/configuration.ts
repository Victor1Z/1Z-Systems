/**
 * Configuração da aplicação, lida uma única vez das variáveis de ambiente.
 * Nenhum outro arquivo deve tocar em `import.meta.env` diretamente.
 */

function obrigatoria(chave: keyof ImportMetaEnv, padrao?: string): string {
  const valor = import.meta.env[chave] ?? padrao
  if (valor === undefined || valor === '') {
    throw new Error(`Variável de ambiente ausente: ${chave}`)
  }
  return valor
}

export const configuracao = {
  api: {
    url: obrigatoria('VITE_API_URL', 'http://localhost:5000'),
    prefixo: obrigatoria('VITE_API_PREFIXO', '/api/v1'),
    usarMock: (import.meta.env.VITE_USAR_MOCK ?? 'false') === 'true',
  },
  produto: {
    nome: '1Z Systems',
    nomeCurto: '1Z',
    assinatura: 'Sua vida em um só sistema',
  },
  locale: 'pt-BR',
  moeda: 'BRL',
} as const

export const ehDesenvolvimento = import.meta.env.DEV
