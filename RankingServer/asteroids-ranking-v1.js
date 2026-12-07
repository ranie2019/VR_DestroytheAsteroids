const { LeaderboardsApi } = require("@unity-services/leaderboards-2.0");

const globalId = "asteroids-global-v1";
const scopes = new Set(["global", "nacional", "regional"]);
const validId = value => typeof value === "string" && /^[0-9a-f]{32}$/.test(value);
const validCountry = value => typeof value === "string" && /^[A-Z]{2}$/.test(value);
const validRegion = value => typeof value === "string" && /^[A-Z0-9]{1,8}$/.test(value);
const validInt = value => Number.isInteger(value) && value >= 0 && value <= 2147483647;

function boardId(scope, country, region) {
  if (scope === "global") return globalId;
  if (!validCountry(country)) return null;
  if (scope === "nacional") return "asteroids-country-" + country.toLowerCase();
  if (!validRegion(region)) return null;
  return "asteroids-region-" + country.toLowerCase() + "-" + region.toLowerCase();
}

function readRound(payload, owner) {
  if (typeof payload !== "string" || payload.length > 2048) return null;
  let round;
  try { round = JSON.parse(payload); } catch { return null; }
  if (!round || !validId(round.id) || typeof round.nome !== "string") return null;
  const nome = round.nome.trim();
  const { id, pontos, duracaoMs, codigoPais, regiao } = round;
  if (!nome || [...nome].length > 10 || /[\p{C}<>]/u.test(nome) ||
      !validInt(pontos) || !validInt(duracaoMs) ||
      (codigoPais !== "" && !validCountry(codigoPais)) ||
      (regiao !== "" && (!validCountry(codigoPais) || !validRegion(regiao)))) return null;
  const score = pontos * 2147483648 + duracaoMs;
  if (!Number.isSafeInteger(score)) return null;
  return { id, score, metadata: { owner, nome, pontos, duracaoMs, codigoPais, regiao } };
}

function metadataOf(entry) {
  return typeof entry.metadata === "string" ? JSON.parse(entry.metadata) : entry.metadata;
}

async function findScore(api, project, board, id) {
  try {
    return (await api.getLeaderboardPlayerScore(project, board, id, true)).data;
  } catch (error) {
    if (error.response?.status === 404) return null;
    throw error;
  }
}

async function submit(api, project, payload, owner) {
  const round = readRound(payload, owner);
  if (!round) return 400;
  const previous = await findScore(api, project, globalId, round.id);
  if (previous) {
    const saved = metadataOf(previous);
    if (!saved || Object.keys(round.metadata).some(key => saved[key] !== round.metadata[key])) return 409;
  } else {
    await api.addLeaderboardPlayerScore(project, globalId, round.id, {
      score: round.score, metadata: round.metadata
    });
  }

  const { codigoPais, regiao } = round.metadata;
  const boards = [boardId("nacional", codigoPais), boardId("regional", codigoPais, regiao)];
  let recortePendente = false;
  for (const board of boards.filter(Boolean)) {
    if (await findScore(api, project, board, round.id)) continue;
    try {
      await api.addLeaderboardPlayerScore(project, board, round.id, {
        score: round.score, metadata: round.metadata
      });
    } catch (error) {
      if (error.response?.status !== 404) throw error;
      recortePendente = true;
    }
  }
  return recortePendente ? 424 : 200;
}

function row(entry, scope) {
  const data = metadataOf(entry);
  return {
    nome: data.nome,
    pontos: data.pontos,
    codigoPais: scope === "global" ? data.codigoPais : "",
    posicao: entry.rank + 1
  };
}

async function query(api, project, { aba, id, pais, regiao }, owner) {
  if (!scopes.has(aba)) return { melhores: [], temJogador: false, status: "Invalid ranking" };
  const board = boardId(aba, pais, regiao);
  if (!board) return { melhores: [], temJogador: false, status: "Region not set" };
  const [page, current] = await Promise.all([
    api.getLeaderboardScores(project, board, true, 0, 100),
    validId(id) ? findScore(api, project, board, id) : null
  ]);
  const melhores = page.data.results.map(entry => row(entry, aba));
  const temJogador = Boolean(current && metadataOf(current)?.owner === owner);
  return temJogador ? { melhores, temJogador, jogador: row(current, aba) } : { melhores, temJogador };
}

module.exports = async ({ params, context }) => {
  const { projectId, playerId, serviceToken } = context;
  if (!playerId || !serviceToken) throw new Error("Missing authenticated Cloud Code context");
  const api = new LeaderboardsApi({ accessToken: serviceToken });
  if (params.operacao === "registrar") return submit(api, projectId, params.payload, playerId);
  if (params.operacao === "consultar") return query(api, projectId, params, playerId);
  throw new Error("Invalid ranking operation");
};
