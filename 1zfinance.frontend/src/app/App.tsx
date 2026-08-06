import { RouterProvider } from 'react-router-dom'
import { Provedores } from './providers'
import { criarRoteador } from './router'

const roteador = criarRoteador()

export function App() {
  return (
    <Provedores>
      <RouterProvider router={roteador} />
    </Provedores>
  )
}
