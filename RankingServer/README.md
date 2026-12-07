# Ranking de Destroy the Asteroids

## Teste local

Use Node.js 24. No diretório RankingServer, execute:

    node server.mjs

O servidor abre em 127.0.0.1:8787 e mantém as partidas em data/ranking.sqlite.
No Unity Editor, deixe Endereco Https vazio para usar esse servidor.
Abra Inicio, encerre uma partida, escolha a região se quiser e confirme o nome.

## Servidor compartilhado

Execute server.mjs em um host com Node.js 24 e volume persistente.
Configure RANKING_DB no volume e exponha a API via HTTPS usando um proxy.
O processo escuta em HOST e PORT. Os padrões são 127.0.0.1 e 8787.
Configure Endereco Https em PLACAR ONLINE > Placar Online Client na cena Inicio antes de montar a build.

Endpoints

- GET /health
- POST /partidas recebe id, nome, pontos, duracaoMs, codigoPais e regiao.
- GET /ranking?aba=global|nacional|regional&id=...&pais=...&regiao=...

Os resultados são calculados por pontos, duração e ordem de chegada. O limite de 100 é aplicado à consulta da lista. A posição individual conta todas as partidas melhores no recorte.

A API de teste valida formato, escopo e reenvio com o mesmo ID. Antes de abrir o endpoint de escrita ao público, adicione autenticação e validação da origem das pontuações. O Unity ainda envia o resultado calculado pelo cliente.

## Unity Gaming Services (homologação)

Script: asteroids-ranking-v1.js. Publicar no Cloud Code com o mesmo nome (sem .js).
Parâmetros de texto: operacao (obrigatório), payload, aba, id, pais e regiao (opcionais).
O script usa o token do serviço. Impedir gravação direta em Leaderboards por jogadores
no Access Control antes de habilitar em uma distribuição pública.

Criar os Leaderboards com ordem decrescente, Keep Best, sem buckets nem reset:
asteroids-global-v1, asteroids-country-br e asteroids-region-br-ce são os IDs iniciais
para homologar o caso Brasil/Ceará. Os demais recortes seguem o mesmo padrão usando
os códigos em minúsculas. Todos os recortes oferecidos pelo cliente precisam ser
provisionados antes do lançamento. Um recorte ausente deixa o envio pendente para
repetição, inclusive quando a etapa global já concluiu.

Antes de ligar Usar Unity Cloud no cliente, confirmar com o serviço real que o
token Cloud Code aceita o ID de partida como identificador da entrada em Leaderboards.
Isso é necessário para registrar duas partidas com nomes diferentes sob a mesma
sessão do headset. Validar também a ordenação nativa quando pontos e duração são
idênticos. A pontuação composta preserva os milissegundos até 4.194.303 pontos.
Pontuações superiores ficam no ranking offline. Validação de formato e sessão
anônima não comprovam que uma partida foi jogada.

