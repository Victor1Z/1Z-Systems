// Encerra o processo que está escutando na porta do Vite (ver server.port em vite.config.ts).
// Necessário porque `npm run dev` costuma ser iniciado em background por outra ferramenta,
// sem um terminal em foreground para dar Ctrl+C.
import { execSync } from 'node:child_process'

const PORTA = 5173

function pidsWindows(porta) {
  // Sem filtro `-p tcp`: no Windows esse filtro descarta os listeners em IPv6 (ex.: [::1]:5173),
  // que é onde o Vite escuta por padrão.
  const saida = execSync(`netstat -ano`, { encoding: 'utf8' })
  const pids = new Set()
  for (const linha of saida.split('\n')) {
    const colunas = linha.trim().split(/\s+/)
    if (colunas.length < 5) continue
    const [protocolo, enderecoLocal, , estado, pid] = colunas
    if (protocolo !== 'TCP') continue
    if (estado !== 'LISTENING') continue
    if (!enderecoLocal.endsWith(`:${porta}`)) continue
    pids.add(pid)
  }
  return [...pids]
}

function pidsPosix(porta) {
  const saida = execSync(`lsof -t -i tcp:${porta} -sTCP:LISTEN`, { encoding: 'utf8' })
  return saida.split('\n').map((l) => l.trim()).filter(Boolean)
}

function matar(pid) {
  if (process.platform === 'win32') {
    execSync(`taskkill /PID ${pid} /F`, { stdio: 'ignore' })
  } else {
    process.kill(Number(pid), 'SIGTERM')
  }
}

try {
  const pids = process.platform === 'win32' ? pidsWindows(PORTA) : pidsPosix(PORTA)

  if (pids.length === 0) {
    console.log(`Nenhum processo escutando na porta ${PORTA}.`)
    process.exit(0)
  }

  for (const pid of pids) {
    matar(pid)
    console.log(`Processo ${pid} (porta ${PORTA}) encerrado.`)
  }
} catch (erro) {
  if (erro.status === 1) {
    console.log(`Nenhum processo escutando na porta ${PORTA}.`)
    process.exit(0)
  }
  throw erro
}
