import { Botao } from '@/shared/components/Botao'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { useCarteiras, useSelecionarCarteira } from '../hooks/usar-carteiras'

interface SeletorDeCarteiraProps {
  aoCriarNova: () => void
}

/**
 * Troca a carteira ativa do usuário.
 *
 * A seleção é gravada no **backend** (`core.preferencia_usuario`, C-06), não em
 * estado local: trocar de carteira muda o contexto de toda tela do módulo, e
 * essa escolha precisa acompanhar a pessoa entre máquinas e sessões.
 *
 * Carteira encerrada não aparece na lista — o backend recusa selecioná-la.
 * Continua acessível pela tela de carteiras, onde pode ser reativada.
 */
export function SeletorDeCarteira({ aoCriarNova }: SeletorDeCarteiraProps) {
  const { data: carteiras, isPending } = useCarteiras()
  const selecionar = useSelecionarCarteira()

  if (isPending) {
    return <Esqueleto className="h-10 w-52 rounded-lg" />
  }

  const ativas = (carteiras ?? []).filter((carteira) => carteira.ativa)
  const atual = ativas.find((carteira) => carteira.selecionada) ?? ativas[0]

  return (
    <div className="flex items-center gap-2">
      <label htmlFor="seletor-carteira" className="sr-only">
        Carteira
      </label>
      <select
        id="seletor-carteira"
        value={atual?.id ?? ''}
        disabled={ativas.length === 0 || selecionar.isPending}
        onChange={(evento) => selecionar.mutate(evento.target.value)}
        className="h-10 rounded-lg border border-borda-forte bg-superficie px-3 pr-8 text-sm text-texto-forte focus:border-marca-600 focus:ring-2 focus:ring-marca-600/20 focus:outline-none disabled:text-texto-tenue"
      >
        {ativas.length === 0 && <option value="">Nenhuma carteira</option>}
        {ativas.map((carteira) => (
          <option key={carteira.id} value={carteira.id}>
            {carteira.nome}
          </option>
        ))}
      </select>

      <Botao variante="secundario" icone="mais" onClick={aoCriarNova}>
        Nova carteira
      </Botao>
    </div>
  )
}
