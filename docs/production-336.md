# Passe de producao 336 — papeis de um time FPS aplicados ao Nexus

Estudo (2026-12-18) dos repositorios indicados pelo Gilson, somente leitura,
sem instalar executavel de terceiro:
- GameDev-Toolkit/awesome-GameDev-tool — catalogo de ferramentas por etapa
  (engines, arte 3D, level design, audio, multiplayer, QA, publicacao).
- skywind3000/awesome-gamedev — recursos classicos de graficos, codigo,
  audio, livros e fontes completas de jogos.
- gamedev-skills/awesome-gamedev-agent-skills — skills de agente por area
  (Unity, FPS, game feel, UI/UX, level design, audio, performance, QA).

## Como cada papel entrou nesta build
- Programador: sem camada nova; mudanca dentro dos donos existentes
  (NexusCompetitive, NexusCanvasUI), registro central do bootstrap.
- Level designer: marcadores A/B sobre os sites (billboard, placa sobria)
  e faixas de rota no chao do meio para A e B, aterradas por raycast,
  sem colisor. Leitura de mapa sem tutorial e sem neon.
- Game designer / UI: cartao de objetivo em Canvas no topo central ao
  entrar na partida, some sozinho em 6 s; nada sobre mira ou botoes.
- QA/tester: contador de travadas (>50 ms) e pior frame; faixa
  "FPS / MIN / TRAVADAS" no canto inferior esquerdo, so com o contador
  de FPS ligado nas configuracoes (NEXUS_SHOW_FPS).
- Arte 3D/animacao e som: ja existentes e mantidos (viewmodel CC0 + maos
  Meshy com animacao procedural; audio de tiro/hitmarker). Nao duplicar.
- Rede/producao/marketing: servidor autoritativo continua proposta
  aguardando aprovacao de custo; site/source seguem automatizados.

## Regras mantidas
agents/main, sem branch nova, sem login/assinatura, sem vibracao,
sem deletar asset, source pareada com o IPA antes de anunciar.
