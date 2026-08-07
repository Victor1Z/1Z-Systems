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
  /**
   * Provedor de identidade. A URL precisa ser exatamente a mesma configurada em
   * `Keycloak:Authority` no backend — o `iss` do token é montado a partir dela, e a API compara
   * emissor string com string.
   */
  keycloak: {
    url: obrigatoria('VITE_KEYCLOAK_URL', 'http://localhost:8080'),
    realm: obrigatoria('VITE_KEYCLOAK_REALM', '1z-systems'),
    clientId: obrigatoria('VITE_KEYCLOAK_CLIENT_ID', 'onez-frontend'),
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
