import { useEffect, useState } from 'react'

/** Evita disparar uma consulta a cada tecla em campos de busca. */
export function useDebounce<T>(valor: T, milissegundos = 350): T {
  const [valorAtrasado, setValorAtrasado] = useState(valor)

  useEffect(() => {
    const temporizador = setTimeout(() => setValorAtrasado(valor), milissegundos)
    return () => clearTimeout(temporizador)
  }, [valor, milissegundos])

  return valorAtrasado
}
