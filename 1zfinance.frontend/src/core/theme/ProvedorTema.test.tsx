import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { CHAVE_TEMA } from './contexto'
import { ProvedorTema } from './ProvedorTema'
import { SeletorTema } from './SeletorTema'
import { useTema } from './usar-tema'

/** Ouvintes registrados pelo provedor, para simular a troca de tema do sistema. */
let ouvintes: ((evento: MediaQueryListEvent) => void)[] = []

function simularSistema(escuro: boolean) {
  ouvintes = []
  window.matchMedia = vi.fn().mockImplementation((consulta: string) => ({
    matches: escuro,
    media: consulta,
    onchange: null,
    addEventListener: (_: string, ouvinte: (evento: MediaQueryListEvent) => void) => {
      ouvintes.push(ouvinte)
    },
    removeEventListener: vi.fn(),
    addListener: vi.fn(),
    removeListener: vi.fn(),
    dispatchEvent: vi.fn(),
  }))
}

function Sonda() {
  const { preferencia, temaEfetivo } = useTema()
  return <p data-testid="sonda">{`${preferencia}/${temaEfetivo}`}</p>
}

function montar() {
  return render(
    <ProvedorTema>
      <Sonda />
      <SeletorTema />
    </ProvedorTema>,
  )
}

const sonda = () => screen.getByTestId('sonda').textContent
const temEscuro = () => document.documentElement.classList.contains('dark')

afterEach(() => {
  ouvintes = []
})

describe('ProvedorTema', () => {
  it('começa em "sistema" quando nada foi escolhido antes', () => {
    simularSistema(false)
    montar()

    expect(sonda()).toBe('sistema/claro')
    expect(screen.getByRole('radio', { name: 'Sistema' })).toBeChecked()
  })

  it('em "sistema", acompanha o sistema operacional em modo escuro', () => {
    simularSistema(true)
    montar()

    expect(sonda()).toBe('sistema/escuro')
    expect(temEscuro()).toBe(true)
  })

  it('reage à troca de tema do sistema com a aplicação aberta', () => {
    simularSistema(false)
    montar()
    expect(temEscuro()).toBe(false)

    // O SO virou para escuro — nenhum recarregamento envolvido.
    act(() => {
      ouvintes.forEach((ouvinte) => ouvinte({ matches: true } as MediaQueryListEvent))
    })

    expect(sonda()).toBe('sistema/escuro')
    expect(temEscuro()).toBe(true)
  })

  it('a escolha explícita ignora o sistema e sobrevive à remontagem', async () => {
    simularSistema(true)
    const { unmount } = montar()

    await userEvent.click(screen.getByRole('radio', { name: 'Claro' }))

    expect(sonda()).toBe('claro/claro')
    expect(temEscuro()).toBe(false)
    expect(localStorage.getItem(CHAVE_TEMA)).toBe('claro')

    unmount()
    document.documentElement.classList.remove('dark')
    montar()

    expect(sonda()).toBe('claro/claro')
    expect(temEscuro()).toBe(false)
  })

  it('voltar para "sistema" devolve o controle ao sistema operacional', async () => {
    simularSistema(true)
    localStorage.setItem(CHAVE_TEMA, 'claro')
    montar()
    expect(temEscuro()).toBe(false)

    await userEvent.click(screen.getByRole('radio', { name: 'Sistema' }))

    expect(sonda()).toBe('sistema/escuro')
    expect(temEscuro()).toBe(true)
  })

  it('ignora um valor inválido no armazenamento em vez de quebrar', () => {
    simularSistema(false)
    localStorage.setItem(CHAVE_TEMA, 'arco-iris')
    montar()

    expect(sonda()).toBe('sistema/claro')
  })
})
