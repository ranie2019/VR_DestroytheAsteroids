import { createServer } from 'node:http';
import { mkdirSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { DatabaseSync } from 'node:sqlite';

const databasePath = resolve(process.env.RANKING_DB || './data/ranking.sqlite');
mkdirSync(dirname(databasePath), { recursive: true });
const db = new DatabaseSync(databasePath);
db.exec(`
  PRAGMA journal_mode = WAL;
  CREATE TABLE IF NOT EXISTS partidas (
    ordem INTEGER PRIMARY KEY,
    id TEXT UNIQUE NOT NULL,
    nome TEXT NOT NULL,
    pontos INTEGER NOT NULL,
    duracaoMs INTEGER NOT NULL,
    codigoPais TEXT NOT NULL,
    regiao TEXT NOT NULL
  );
  CREATE INDEX IF NOT EXISTS global_ordem ON partidas (pontos DESC, duracaoMs DESC, ordem ASC);
  CREATE INDEX IF NOT EXISTS pais_ordem ON partidas (codigoPais, pontos DESC, duracaoMs DESC, ordem ASC);
  CREATE INDEX IF NOT EXISTS regiao_ordem ON partidas (codigoPais, regiao, pontos DESC, duracaoMs DESC, ordem ASC);
`);

const insert = db.prepare(`INSERT INTO partidas (id,nome,pontos,duracaoMs,codigoPais,regiao)
  VALUES (?,?,?,?,?,?) ON CONFLICT(id) DO NOTHING`);
const find = db.prepare('SELECT * FROM partidas WHERE id = ?');
const queries = {
  global: preparar('1=1'),
  nacional: preparar('codigoPais = ?'),
  regional: preparar('codigoPais = ? AND regiao = ?')
};

function preparar(filter) {
  return {
    top: db.prepare(`SELECT nome,pontos,codigoPais,regiao FROM partidas WHERE ${filter}
      ORDER BY pontos DESC,duracaoMs DESC,ordem ASC LIMIT 100`),
    antes: db.prepare(`SELECT COUNT(*) AS total FROM partidas WHERE ${filter} AND
      (pontos > ? OR (pontos = ? AND duracaoMs > ?) OR (pontos = ? AND duracaoMs = ? AND ordem < ?))`)
  };
}

function enviar(res, status, value) {
  res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' });
  res.end(JSON.stringify(value));
}

const idValido = id => typeof id === 'string' && /^[0-9a-f]{32}$/.test(id);
const paisValido = pais => typeof pais === 'string' && /^[A-Z]{2}$/.test(pais);
const regiaoValida = regiao => typeof regiao === 'string' && /^[A-Z0-9]{1,8}$/.test(regiao);
const numeroValido = n => Number.isInteger(n) && n >= 0 && n <= 2147483647;

async function lerPartida(req) {
  let entrada = '';
  for await (const parte of req) {
    entrada += parte;
    if (entrada.length > 2048) throw new Error('body_too_large');
  }
  const p = JSON.parse(entrada);
  if (!p || typeof p !== 'object') return null;
  const nome = typeof p.nome === 'string' ? p.nome.trim() : '';
  if (!idValido(p.id) || !nome || Array.from(nome).length > 10 || /[\p{C}<>]/u.test(nome) ||
      !numeroValido(p.pontos) || !numeroValido(p.duracaoMs) ||
      (p.codigoPais !== '' && !paisValido(p.codigoPais)) ||
      (p.regiao !== '' && (!paisValido(p.codigoPais) || !regiaoValida(p.regiao)))) return null;
  return { ...p, nome };
}

const server = createServer(async (req, res) => {
  try {
    const url = new URL(req.url, 'http://localhost');
    if (req.method === 'GET' && url.pathname === '/health') return enviar(res, 200, { ok: true });
    if (req.method === 'POST' && url.pathname === '/partidas') {
      let p;
      try { p = await lerPartida(req); } catch { return enviar(res, 400, { erro: 'invalid_body' }); }
      if (!p) return enviar(res, 400, { erro: 'invalid_round' });
      insert.run(p.id, p.nome, p.pontos, p.duracaoMs, p.codigoPais, p.regiao);
      const saved = find.get(p.id);
      if (['nome','pontos','duracaoMs','codigoPais','regiao'].some(key => saved[key] !== p[key])) {
        return enviar(res, 409, { erro: 'round_already_exists' });
      }
      return enviar(res, 200, { id: p.id });
    }
    if (req.method === 'GET' && url.pathname === '/ranking') {
      const filtro = url.searchParams.get('aba');
      if (!Object.hasOwn(queries, filtro)) return enviar(res, 400, { erro: 'invalid_scope' });
      const id = url.searchParams.get('id') || '';
      const partida = idValido(id) ? find.get(id) : null;
      const pais = partida?.codigoPais || url.searchParams.get('pais') || '';
      const regiao = partida?.regiao || url.searchParams.get('regiao') || '';
      if ((filtro !== 'global' && !paisValido(pais)) || (filtro === 'regional' && !regiaoValida(regiao))) {
        return enviar(res, 200, { melhores: [], temJogador: false, status: 'Region not set' });
      }
      const args = filtro === 'regional' ? [pais, regiao] : filtro === 'nacional' ? [pais] : [];
      const consulta = queries[filtro];
      const melhores = consulta.top.all(...args).map((row, index) => ({ ...row, regiao: filtro === 'nacional' ? row.regiao : '', posicao: index + 1 }));
      const pertence = partida && (filtro === 'global' || (partida.codigoPais === pais &&
        (filtro !== 'regional' || partida.regiao === regiao)));
      if (!pertence) return enviar(res, 200, { melhores, temJogador: false });
      const { nome, pontos, duracaoMs, codigoPais, regiao: regiaoJogador, ordem } = partida;
      const { total } = consulta.antes.get(...args, pontos, pontos, duracaoMs, pontos, duracaoMs, ordem);
      return enviar(res, 200, { melhores, temJogador: true, jogador: { nome, pontos, codigoPais, regiao: filtro === 'nacional' ? regiaoJogador : '', posicao: total + 1 } });
    }
    return enviar(res, 404, { erro: 'not_found' });
  } catch (error) {
    console.error(error.message);
    if (!res.headersSent) enviar(res, 500, { erro: 'server_error' });
  }
});

server.listen(Number(process.env.PORT || 8787), process.env.HOST || '127.0.0.1', () => {
  console.log(`Ranking disponível em ${JSON.stringify(server.address())}`);
});
