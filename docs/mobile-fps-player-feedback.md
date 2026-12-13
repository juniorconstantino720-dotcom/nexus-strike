# Nexus Strike — feedback de jogadores de FPS mobile

Pesquisa feita em 2026-12-12 a partir de feedback público de jogadores e
análises de FPS mobile (COD Mobile, PUBG Mobile, Free Fire e similares),
cruzada com o código atual da branch `agents/main`.

Regras respeitadas: somente `agents/main`; nenhuma alteração em
assinatura/signing, bundle ID, login/autenticação ou Firebase.

## O que os jogadores mais pedem (em ordem)

1. **Performance estável acima de gráfico bonito.** Lag, queda de FPS,
   travadas e superaquecimento são a reclamação dominante, inclusive em
   iPhones. FPS estável também melhora mira e resposta do toque.
2. **Controles que deixam mover, mirar e atirar ao mesmo tempo.** HUD
   personalizável (2, 3 ou 4 dedos), tamanho/opacidade dos botões,
   sensibilidade separada para hip-fire e ADS (e por mira), giroscópio e
   aim assist perceptível sem ser apelativo.
3. **Resposta e justiça.** Movimento responsivo, registro de tiro
   confiável, ping equilibrado (não morrer atrás da cobertura) e
   anti-cheat visível.
4. **Feedback de combate claro.** Hitmarker visual e sonoro, som de
   headshot/kill distinto, passos direcionais, recoil e spread legíveis,
   dano recebido óbvio sem poluir a tela.
5. **HUD limpo e confiável.** Safe area respeitada, elementos que não
   somem nem mudam de lugar após update, leitura rápida de vida/munição.
6. **Gameplay antes de cosmético.** Jogadores veteranos pedem sensação de
   jogo, mapas/modos e matchmaking (inclusive FPP) antes de skins/eventos.

Fontes consultadas:
- https://www.gamespot.com/reviews/call-of-duty-mobile-review-boots-on-the-go/1900-6417357/
- https://www.answeroverflow.com/m/1471932707691954401
- https://larohub.ph/en/why-aim-assist-not-working-mobile-fps-games-2026/
- https://docs.unity3d.com/Packages/com.unity.inputsystem@1.4/manual/Sensors.html

## O que o Nexus Strike já tinha (auditoria de 2026-12-12)

- Sensibilidade de toque e ADS separadas, salvas e ajustáveis no lobby.
- HUD personalizável: posição, escala de botões/HUD e opacidade salvas.
- Dedo no botão de atirar também controla a câmera (mover + mirar + atirar).
- Dead zone do joystick com reescala, slide, sprint com FOV/bob, recoil,
  spread por movimento/ADS e bloom recuperável.
- Hitmarker visual, killfeed, flash de dano, shake/hit-stop, vibração em
  acerto e áudio espacial procedural (tiros, passos, impactos).
- Alvo de 60 FPS, MSAA reduzido no mobile e contador de FPS opcional.

## Aplicado nesta rodada

- **Governador adaptativo de performance**
  (`Assets/Scripts/Feedback/NexusMobilePerformance.cs`): mantém resolução
  nativa enquanto o FPS alvo se sustenta; sob carga sustentada reduz a
  escala de renderização do URP em passos de 10% (mínimo 70%) e volta a
  subir após folga sustentada, com histerese para não pulsar a imagem.
  Alvo padrão estável de 60 FPS; 90/120 só via `NEXUS_TARGET_FPS` e apenas
  se a tela atualizar nessa taxa (ProMotion). O contador opcional agora
  mostra FPS e escala atual para validação no aparelho.
- **Hitmarker sonoro em todo acerto** (`FPSWeapon.cs` +
  `NexusGameAudio.cs`): o som existia mas nunca era chamado. Acerto comum
  toca o tick; headshot toca mais agudo/forte; o tiro letal mantém o som
  de kill distinto.

## Próximas prioridades (exigem teste no iPhone)

1. **Giroscópio de mira** (ligado/desligado + sensibilidade, idealmente só
   no ADS como opção): os eixos do sensor dependem de orientação e da
   configuração de compensação; não deve ir para a branch sem validação
   em aparelho real.
2. **Aim assist de toque** sutil (desaceleração perto do alvo), com
   intensidade configurável e desligável.
3. **Presets de qualidade/FPS na tela de configurações**
   (Performance 60 / Equilibrado / Qualidade, e 120 FPS em ProMotion),
   ligados ao governador acima.
4. **Presets de HUD** 2/3/4 dedos e botão de tiro esquerdo adicional.
5. **Treino/calibração de sensibilidade** curto ao primeiro uso.
6. **Telemetria de partida** (FPS médio, quedas, ping) para decidir
   balanceamento e matchmaking com dados, sem coletar dados de login.

## Validação pendente

- Build iOS da `agents/main` e teste em iPhone real: FPS/escala no
  contador durante tiroteio, aquecimento após 10-15 min, hitmarker
  audível sem mascarar passos, e nenhuma regressão de HUD/login.
- Nenhum resultado de build ou teste em aparelho é afirmado neste arquivo.

## Rodada 2 — giroscópio, aim assist e pacote iOS (2026-12-12)

Build 260 (profile renovado) deu sucesso antes desta rodada.

- **Giroscópio opt-in** (`NexusMobileControls.ReadGyroLook`): desligado por
  padrão, sensibilidade própria (0,2–3,0) salva, soma ao toque sem
  substituí-lo, efeito reduzido a 45% no ADS, dead zone anti-drift e teto
  de 6°/frame contra spike do sensor. Sinais por orientação
  (landscape-left/right); se um eixo vier invertido no aparelho, corrigir
  sem rebuild via PlayerPrefs `NEXUS_GYRO_INVERT_X` / `NEXUS_GYRO_INVERT_Y`.
- **Aim assist de toque** (`FPSPlayerController.ApplyAimAssist`): ligado por
  padrão, desligável. Só age com mira em movimento ou ADS, cone estreito
  (4° hip / 6,5° ADS), alvo inimigo vivo com linha de visada livre até o
  peito (nunca através de parede), fricção + magnetismo limitado a
  6–10°/s. Rescan a 15 Hz usando o registro `FPSDamageable.ActiveInstances`.
- **Configurações refeitas em 2 colunas** (landscape iPhone): antes, em tela
  compacta, sensibilidade ADS e contador de FPS sumiam. Agora tudo cabe e
  aplica na hora, sem botão salvar: mira, ADS, giroscópio (+sensibilidade),
  aim assist, FPS alvo (30/60/90/120, limitado pela tela), preset gráfico
  (Performance/Equilibrado/Qualidade), volume, contador de FPS, tamanhos
  de botões/HUD/opacidade e editor de HUD.
- **Presets ligados ao governador**: Performance baixa o piso de escala de
  renderização para 60% e desliga MSAA (menos calor); Qualidade sobe o piso
  para 85% e MSAA 4x; Equilibrado mantém 70%/2x.
- **Feedback**: clique de arma vazia quando acaba munição e reserva
  (`PlayEmpty` existia e nunca era chamado); trauma de câmera proporcional
  ao pouso de queda alta.
- **Performance**: steering dos bots com cache de ~8 Hz (era até 10
  spherecasts/frame/bot), time do bot em cache, controller de squad em
  cache na arma (sem `FindObjectOfType` a cada kill).

### Checklist de teste no iPhone (rodada 2)

1. Configurações: todos os controles visíveis em landscape, sem corte.
2. Giroscópio ligado: virar o iPhone esquerda/direita gira a mira no mesmo
   sentido; inclinar para frente/trás sobe/desce; parado não deriva;
   no ADS o movimento é mais fino. Se inverter, anotar qual eixo.
3. Aim assist: mirar perto de bot desacelera e ajuda a parar nele; atrás
   de parede não puxa; desligado volta ao comportamento anterior.
4. FPS alvo 90/120 em ProMotion sustenta sem esquentar demais; preset
   Performance roda mais frio; volume responde na hora.
5. Esvaziar munição e reserva: clique seco audível, sem travar o gatilho.
6. Queda de altura: leve impacto de câmera ao pousar.
7. Regressão: login, HUD, botões e partida normais.


## Rodada 3 — Direção Standoff-like (inspiração, sem copiar IP/assets)

Já existia: lobby/HUD com minimapa, killfeed, placar, vida/colete, economia por
round (compra de rifle/sniper/colete/munição/granadas), skins procedurais,
XP/nível/rank, bots com audição e reação, início de round de pistola.

Aplicado nesta rodada:
- **TTK tático**: dano por região (cabeça x2, tronco x1, pernas x0,75) +
  falloff por distância por categoria de arma.
- **Spray controlável**: padrão de recoil determinístico (climb crescente +
  sway em curva fixa), sem aleatoriedade pura — dá pra aprender e puxar contra.
- **Categorias de arma**: rifle automático, pistola e sniper semi-automáticas
  (um toque por tiro), reload/spread/recoil/falloff próprios por categoria.
  Nomes genéricos: RIFLE / PISTOLA / SNIPER / FACA.
- **Aviso de pouca munição** ao chegar em 5 balas.
- **Passos de bots audíveis** (espacial): som vira informação de posição.
- **Bots justos**: precisão cai com a distância; seguram ângulo com drift
  lateral lento em vez de dançar.
- **Missão diária local**: 10 kills/dia = +200 XP; estatísticas locais de
  kills/headshots (sem Firebase/compras).
- **Fundação Defuse** (`NexusDefuseObjective`): inerte salvo
  `PlayerPrefs NEXUS_MODE=defuse`; sites por marcadores `Site_A/Site_B` ou
  spawns extremos; plantar segurando posição 3s, timer 40s com beeps
  acelerando, defuse 5s, recompensas XP/créditos.

### Roadmap Standoff-like (fases)
1. **Feel**: inspeção de arma, troca de arma animada, escopo sniper com
   sensibilidade própria, dano direcional no HUD, sons por categoria.
2. **Modos**: seletor de modos no lobby (Deathmatch / Squad / Defuse),
   Defuse completo 5v5 com bots plantando/defusando e economia por round,
   Arms Race (progressão de armas por kill).
3. **Lobby/Inventário**: tela de inventário com skins por arma, perfil com
   estatísticas e missão diária visível, ranking local.
4. **Armas**: SMG e shotgun (novos slots/perfis), acessórios procedurais
   (mira, silenciador com efeito no ruído), skins por arma persistidas.
5. **Bots táticos**: avançar em grupo, segurar ângulo em site, usar
   granadas, plantar/defusar, dificuldade adaptativa.
6. **Progressão**: missões semanais, passe local de recompensas cosméticas,
   temporadas locais.

### Checklist iPhone — rodada 3
- [ ] Spray de rifle: recoil sobe em padrão e dá pra compensar puxando pra baixo
- [ ] Pistola/sniper: segurar o dedo NÃO atira repetido; um toque = um tiro
- [ ] Headshot mata mais rápido; tiro na perna/longe causa menos dano
- [ ] Passos de bot audíveis e direcionais; bot longe erra mais que bot perto
- [ ] Aviso "POUCA MUNICAO" em 5 balas; missão diária completa em 10 kills
- [ ] Regressão: login, HUD, troca de arma, compra, respawn

## Rodada 4 — todas as fases do roadmap (2026-12-12)

- **Fase 2 Modos**: seletor do lobby agora tem TEAM DM / DEFUSE /
  COUNTER SQUAD funcionais, grava `NEXUS_MODE` e ativa o objetivo
  Defuse ao iniciar (antes os modos 2/3 eram "EM BREVE" travados).
- **Fase 3 Lobby/Inventário**: arsenal com 6 armas, troca de skin e
  silenciador ON/OFF no card; perfil mostra kills/headshots; missões
  mostram progresso real.
- **Fase 4 Armas**: SMG (slot 5, automática, curta distância) e
  shotgun (slot 6, 8 projéteis por tiro, falloff forte), compra na
  economia (700/900), silenciador reduz ruído do tiro (bots ouvem
  menos) e volume. Visual SMG/shotgun reutiliza o do rifle até haver
  modelos próprios — limitação documentada, sem asset inventado.
- **Fase 5 Bots táticos**: bot inimigo avança ao site e planta; bot
  aliado vai defusar; bots seguram o objetivo com drift de ângulo;
  granada de fragmentação contra o jogador a média distância (com
  cooldown); dificuldade adaptativa leve conforme kills da sessão.
- **Fase 6 Progressão**: missão semanal (50 kills = +500 XP), passe
  local por tier de nível visível nas missões, estatísticas no perfil.

Restante inviável sem aparelho/assets: modelos próprios SMG/shotgun,
inspeção de arma animada, escopo sniper dedicado e Defuse 5v5 com
rounds completos (o objetivo roda sobre a base Squad atual).

### Checklist iPhone — rodada 4
- [ ] Lobby: trocar entre DM/DEFUSE/SQUAD e jogar cada um
- [ ] Defuse: bot inimigo planta (banner), aliado ajuda a defusar
- [ ] SMG spray rápido; shotgun de perto apaga, de longe não
- [ ] Silenciador ON: tiro mais baixo, bot demora a reagir
- [ ] Missões diária/semanal e tier do passe com progresso real
- [ ] Regressão: login, HUD, compra, troca de arma (slots 1-6)

## Rodada 5 — restante do roadmap + apresentação (2026-12-12)

Feedback do Gilson com a página oficial do Standoff 2: ainda está longe.
Plano de paridade honesto, sem copiar assets/IP/nomes:

### (a) Sistemas que código fecha (em andamento/feito)
- Feel/controles: giroscópio, aim assist, spray determinístico, TTK por
  região, escopo sniper dedicado, inspeção procedural, 120 FPS onde a
  tela suporta, governador adaptativo.
- Modos offline com bots: Team DM, Defuse com rounds/placar/troca de
  lados/economia, Counter Squad; bots plantam/defusam/usam granada.
- Meta local: arsenal, skins/adesivos/amuletos procedurais, missões,
  passe local, rank/classe locais, estatísticas.
- Apresentação por código: céu/iluminação/fog/sombras, HUD/lobby
  táticos, sons procedurais, feedback de kill/headshot.

### (b) Exige assets/mapas/modelos novos (não é só código)
- Modelos de armas detalhados (20+), animações de mãos/recarga/inspeção
  autorais, agentes/personagens com skins, mapas detalhados com
  texturas/materiais autorais, efeitos e sons gravados.
- Caminho: modelagem/texturização próprias ou licenças compatíveis,
  importação e otimização mobile; viewmodels procedurais atuais são
  ponte, não destino.

### (c) Exige multiplayer real/servidores
- Partidas online, matchmaking por rank, clãs, temporadas, anti-cheat,
  economia/loja real, battle pass online.
- Caminho: backend dedicado (servidor autoritativo, contas, filas),
  custo de hospedagem e moderação; nada disso se resolve só no cliente.

Aplicado nesta rodada:
- **Apresentação ligada**: `NexusVisuals.Apply()` nunca era chamado;
  bootstrap agora aplica céu procedural, sol quente, ambient trilight,
  fog e sombras. Sol mais forte, fog mais leve, sombra mais distante.
- **SMG e shotgun com viewmodels próprios** procedurais (primitivas):
  SMG compacta com red dot e carregador longo; shotgun pump com madeira.
- **Escopo sniper dedicado**: ADS com sniper = FOV 27, sensibilidade
  0,42x, overlay de luneta com retículo (crosshair normal some).
- **Inspeção de arma** procedural (tecla I; animação de levantar/girar
  o viewmodel por 1,8s). Botão mobile fica para rodada de HUD.
- **Defuse com rounds**: placar de rounds no HUD, timer de round 100s,
  troca de lados a cada 3 rounds (jogador ataca primeiro), economia por
  round (vitória/derrota), fim de partida em 4 rounds, plantar só no
  ataque e defusar só dispositivo inimigo.
- **Arsenal expandido**: 9 skins, adesivos e amuletos procedurais
  cicláveis no lobby (cards Pistola/Sniper) e aplicados no viewmodel.
- **Rank/classe locais**: Bronze→Mestre por pontos (XP/kills/headshots)
  e classe por taxa de headshot, visíveis no perfil.
- **Buy menu**: SMG $700 e Shotgun $900 agora compráveis na loja
  (antes só existiam na economia, sem botão).
- **Feedback**: kill de headshot mostra banner HEADSHOT.

### Checklist iPhone — rodada 5
- [ ] Visual: céu/sol/sombras mais presentes, sem queda de FPS
- [ ] SMG e shotgun com visual próprio ao trocar (slots 5/6)
- [ ] Sniper ADS: luneta, zoom forte, mira fina; sair do ADS volta normal
- [ ] Defuse: placar de rounds, troca de lado no round 4, economia sobe
- [ ] Lobby armas: trocar skin/adesivo/amuleto e ver no jogo
- [ ] Perfil: rank e classe aparecem; loja compra SMG/shotgun
- [ ] Regressão: login, HUD, modos DM/Squad, respawn

## Rodada 6 — assets pesados parados no repo (2026-12-12)

Gilson apontou: já tinha asset pesado no GitHub sem uso. Inventário
(tamanhos do repo; LFS onde indicado) e destino de cada um:

### Aproveitados nesta rodada
Cópias de prefab em `Assets/Resources/NexusAssets/` (GUIDs internos de
mesh/material preservados; só assim entram no build, pois a única cena
do build é a SampleScene) + `NexusAssetDressing` posicionando com
auto-fit por bounds, chão em y=0 e BoxCollider:
- Container industrial (texturas TGA ~12 MB cada no repo, import cap
  2048): perímetro e cover no meio do mapa.
- Barril, lixeira, caixa de madeira, road block, gerador, tanque de
  óleo (TGAs ~2–12 MB): skyline industrial + cover.
- **Pistola real do 4K 3D Weapons Mega Pack** (`Pistol 2.prefab`,
  texturas 4K): substitui o visual da pistola com auto-fit; se não
  carregar, mantém o visual anterior.

### Pesados documentados, sem uso seguro agora (nada deletado)
- `Assets/Models/Characters/Nexus_Soldier_Rigged.glb` e
  `Nexus_Soldier_Rigged_1.glb`: ~31 MB cada, aparentemente duplicados.
  Trocar o modelo dos bots exige validar rig/animação em aparelho;
  candidato a remover duplicata só com autorização do Gilson.
- `Assets/RPG_FPS_game_assets_industrial/Map_v1/Lightmap-0_comp_light.exr`:
  ~38,6 MB, lightmap da cena de showcase do pack, não da SampleScene.
- `Assets/Weapons_ChamferZone/AKM/textures/`: ~133 MB no total
  (normal ~79 MB). O AKM da cena já usa o modelo; ligar essas texturas
  4K/8K no iPhone exige baixar import cap e validar performance.
- Kenney City Kits (Commercial/Industrial/Roads/Suburban): usados só
  pelo editor `NexusMapBuilder` (cena BigCityMap fora do build).
  Entrar no jogo exige gerar/incluir a cena ou dressing por Resources.
- PolyHaven PBR 1K (~13 MB) e prefabs PH_Modular*: materiais já
  referenciados; facades grandes (400–524 KB de prefab) ficam para
  rodada de mapa com teste de FPS.
- `ExternalAssets/Downloaded` vs `Imported`: GLBs duplicados
  (tanque, torre, container etc.); MapBuilder usa os de `Imported`.
- LowPolySoldiers_demo, HorrorTools/MacLessBuilder, Screenshots,
  TutorialInfo: demo/ferramenta, sem uso em gameplay.

### Checklist iPhone — rodada 6
- [ ] Mapa com containers/tanques/lixeiras no perímetro e cover novo
- [ ] Colisão nos props novos (não atravessar container/caixa)
- [ ] Pistola com modelo real, tamanho/orientação certos na mão
- [ ] FPS/temperatura sem piora visível (texturas novas no build)
- [ ] Regressão: login, HUD, modos, troca de arma, respawn

## Rodada 7 — aprendizados da playlist FPS-com-IA (2026-12-12)

Fonte pedida pelo Gilson: playlist do YouTube "Criando um Jogo FPS do
ZERO com IA (Sem Saber Programar)" (Mira Bamba),
https://youtube.com/playlist?list=PLI31Xk0gYvBM — técnicas adaptadas
ao mobile (procedural, sem copiar assets/IP), iOS + Android:

- **Minimapa**: já existia, mas mostrava todos os bots em vermelho.
  Agora mostra aliados (verde), sites A/B e bomba plantada pulsando
  (Defuse); inimigos ocultos (no treino, alvos em vermelho). Eixo de
  frente corrigido. Bomba "caída" não existe no Defuse atual (plant
  é por permanência no site), então o marcador é o da plantada.
- **Kill feed + multi-kill**: já existiam (double→penta); rodada 7
  adiciona som de multi-kill com pitch subindo por streak.
- **Dano flutuante**: número + região (CABECA/TORSO/PERNA) projetado
  do ponto de impacto, some em ~0,85s, teto de 24 popups.
- **Granadas do jogador**: frag/smoke/flash já existiam; agora têm
  prévia de trajetória (linha pontilhada ao mirar ADS ou segurar G,
  mesma física do arremesso) e a flash cega também o próprio jogador
  que olhar pra ela, com overlay branco + ícone de olho procedural.
- **Estande de treino**: modo TREINO no lobby (4º modo), reusa o
  spawner/respawn do deathmatch; painel com toggles BOTS ATIRAM /
  BOTS MOVEM, respawn de alvos (~2s + botão), munição e granadas
  infinitas.
- **Refinos**: wallbang (1 parede fina até ~2,2m, 45% do dano,
  marcador [WB]); quick-switch pra arma anterior (Q / botão TROCA /
  gamepad Y); faca na mão = +12% de velocidade; colete em 2 tiers
  (100 por $650, +50 bônus por $400, teto 150); bot desacelera 45%
  por 0,6s ao ser atingido.
- **Cosmético local**: raridade por skin (COMUM/RARA/EPICA/LENDARIA),
  contador de kills por skin (StatTrak local, PlayerPrefs), finisher
  simples aos 5 kills seguidos (banner + moldura dourada + som) e
  vitrine da skin em destaque no lobby (nome, raridade, kills).

### Checklist iPhone/Android — rodada 7
- [ ] Minimapa: aliados verdes, sem inimigos; Defuse mostra A/B e
      bomba plantada pulsando; frente do mapa = frente do jogador
- [ ] Dano flutuante com região ao acertar; headshot em vermelho
- [ ] Multi-kill com som subindo; 5 seguidos = FINISHER
- [ ] Granadas: trajetória ao mirar; flash própria cega com olho
- [ ] TREINO no lobby: toggles, respawn, munição infinita
- [ ] Wallbang atrás de caixa fina ([WB]); parede grossa bloqueia
- [ ] Quick-switch (botão TROCA), faca mais rápida, colete 150
- [ ] Vitrine no lobby; raridade/kills ao trocar skin
- [ ] Regressão: login, HUD, modos, FPS/temperatura

## Rodada 8 — vídeo do Gilson no iPhone (2026-12-12)

Fonte: vídeo de 44s do jogo rodando. Problemas vistos: círculos de
toque ciano enormes/opacos, minimapa cinza vazio, arma quase invisível,
mapa de caixas planas sem textura, bots como cápsulas vermelhas e
~30 FPS no contador.

- **HUD limpo**: causa achada — diâmetro visual do joystick vinha da
  zona de toque (0,52 da tela) e escala padrão 128%. Agora visual
  limitado (joystick 21%, tiro 14,5%, demais 8,8%), anel branco fino,
  opacidade padrão 22% e migração única dos padrões antigos; zonas de
  toque intactas, tamanho/opacidade continuam ajustáveis.
- **Minimapa**: fundo escuro translúcido, ruas principais, blocos de
  cover (colliders grandes, cache 3s), aliados maiores, seta do
  jogador maior, A/B e bomba como na rodada 7; lookup do Defuse
  cacheado (antes era por frame de GUI).
- **Viewmodel**: pose normalizada se autorada baixa/longe, renderers
  forçados visíveis sem sombra, near clip 0,05 e balanço ao andar
  pela velocidade real.
- **Bots**: se o modelo não carregar (<4 renderers), cápsula some e
  entra soldado humanoide procedural (pernas/braços balançando, colete
  da cor do time, capacete, rifle); modelo real ganha braçadeira do time.
- **Mapa**: texturas procedurais de fachada com janelas (2 tons) nos
  prédios grandes e asfalto no chão; faixas de rua, faixas de
  pedestre, calçadas e postes com cabeça emissiva (sem luz dinâmica
  nem collider).
- **Performance (meta 60 no Equilibrado)**: governador reage em
  0,75s (antes 2s), passo dobrado quando muito abaixo, piso de render
  scale 55%, início em 85%, sombras 38m/média, HDR só no Qualidade,
  props pequenos não projetam sombra.
- **Configurações**: linhas maiores (unit até 66) e cabeçalhos de
  seção MIRA E CONTROLES / JOGO E GRAFICOS.

### Checklist iPhone/Android — rodada 8
- [ ] Botões pequenos/translúcidos; joystick discreto; toque igual
- [ ] Minimapa escuro com ruas/cover/aliados/seta; A/B e bomba
- [ ] Arma sempre visível, balanço ao andar, recuo
- [ ] Bots soldados (nunca cápsula vermelha); cor do time discreta
- [ ] Prédios com janelas, asfalto/faixas/calçadas/postes
- [ ] FPS perto de 60 no Equilibrado; temperatura
- [ ] Configurações legíveis e agrupadas
- [ ] Regressão: login, modos, treino, granadas, HUD editor

## Rodada 9 — prints da build 273 (2026-12-13)

Fonte: prints do Gilson (Arsenal, Configurações, Loja, gameplay/treino):
"muita coisa pra melhorar". Processo (pedido do Gilson, estilo agente de
código Claude Code/Cursor): loop autônomo planejar → editar → verificar →
iterar; antes do push, auto-revisão completa do diff (compilação mental
linha a linha, APIs Unity 6000.6, tipos ambíguos UnityEngine vs URP,
referências cruzadas entre arquivos), corrigindo o que a revisão achar;
só então um push único agrupado. Build não é teste.

- **Arsenal**: lista de armas à esquerda + preview grande à direita
  (silhueta procedural por arma sobre a cor da skin, barras
  dano/cadência/alcance, ações dentro do painel — nada cortado na borda,
  metade direita não fica mais vazia).
- **Loja local funcional**: grade de 17 itens (9 skins, 4 adesivos,
  4 amuletos) com raridade/preço/equipar e saldo visível. Créditos são
  locais (sem compra real): +10 por kill, +300 missão diária, +800
  semanal, bônus inicial único de 1000. Posse em PlayerPrefs; o que já
  estava equipado antes da loja continua seu; TROCAR SKIN/ADESIVO/
  AMULETO cicla só itens possuídos.
- **Configurações**: linhas maiores preenchendo a tela, sliders com
  trilho grosso preenchido e thumb grande tocável, valores em destaque;
  faixa BOTOES/HUD/OPACIDADE com fonte/botões maiores.
- **Gameplay visual**: 4 fachadas com seed (poucas janelas acesas
  quentes/frias, vãos sem janela, veneziana, pilastras, cornija, base
  escura), asfalto mais claro com speckle/manchas, calçada com juntas;
  bot com proporções melhores (torso estreito, calça/bota escuras,
  bolsos, mochila, viseira, aba do capacete) e colete inimigo menos
  saturado; minimapa com prédios como blocos sólidos com borda, cover
  baixo mais apagado, ruas mais largas; painel de treino dentro da
  safe area (não corta mais na direita); vida segmentada estilo Standoff
  com número grande e colete em barra azul abaixo.
- **FPS**: detalhe de rua com static batching (materiais compartilhados),
  corte de sombra em props até 3,2m, cache de cover do minimapa 12s
  (mapa estático), estilo de vida cacheado (sem alocação por frame).

### Checklist iPhone/Android — rodada 9
- [ ] Arsenal: preview + barras; botões dentro do painel; selecionar armas
- [ ] Loja: saldo, comprar skin/adesivo/amuleto, equipar, sem crédito avisa
- [ ] Créditos sobem ao matar/completar missões
- [ ] Configurações preenchem a tela; sliders grossos arrastáveis
- [ ] Fachadas variadas, poucas janelas acesas; chão mais claro
- [ ] Minimapa com blocos de prédio; painel treino inteiro na tela
- [ ] Vida segmentada + colete legíveis; bot não é bloco vermelho
- [ ] FPS mais estável; regressão login/modos/granadas/HUD editor

## Rodada 10 — gráficos (prints build 273, 2026-12-13)

Fonte: prints do Gilson — cena escura, cone/seta amarela gigante no
centro, retângulos pretos nos prédios, caixas flutuando, pistola/sniper
invisíveis na mão, 30 FPS travado a 80% de render.

- **Artefato amarelo**: novo `NexusRound10` desliga a geometria de
  awareness (arcos amarelos de campo de visão) e LineRenderers amarelos
  de debug; trajetória de granada mais fina/translúcida e começando mais
  longe da câmera. Nada cobre o centro da tela.
- **Planos pretos/props flutuantes**: scan esconde renderers de planos
  finos quase pretos (janela/painel mal escalado) encostados em prédio,
  mantendo colliders/gameplay.
- **Luz do dia estilo Standoff**: sol 2.3, ambiente trilight claro
  (intensidade 1.45), céu/fog claros, sombras suaves mais fracas;
  fachadas claras com janelas azuis de reflexo (não pretas), asfalto
  claro, uniforme dos bots mais claro.
- **Personagens**: soldado rigged do repo (~31 MB) não está em
  Resources e não pode ser copiado pelo conector — bots seguem com o
  humanoide procedural (rodadas 8/9), cores de time discretas. Troca
  pelo rigged exige copiar o asset pra Resources com validação de
  rig/animação em aparelho.
- **Armas na mão**: pose/escala do viewmodel normalizadas e renderers
  religados a cada troca de arma e a 1 Hz (todas, pistola/sniper
  inclusas); near clip 0.03.
- **FPS 30 travado**: causa provável nos prints — preset Qualidade +
  alvo 120 com MSAA 4x, sombra High, HDR e piso de render scale 80%
  (governador sem margem). Agora Qualidade usa MSAA 2x, sombra Medium,
  distância 45m, piso 68%; governador avalia a 0.5s com passo maior.
  Meta 60 estável no Equilibrado e no Qualidade.

### Checklist iPhone/Android — rodada 10
- [ ] Sem cone/seta amarela no centro; trajetória fina só mirando
- [ ] Sem retângulos pretos/caixas flutuando nos prédios
- [ ] Dia claro: prédios claros, janelas azuis, chão claro
- [ ] Pistola/sniper/todas as armas visíveis na mão
- [ ] Bots soldados legíveis, cor de time discreta
- [ ] FPS perto de 60 (Equilibrado e Qualidade); temperatura
- [ ] Regressão: login, modos, treino, granadas, minimapa/HUD


## Rodada 11 — correcao da tela preta (build 276, 2026-12-13)

Prints do Gilson na 276: mundo e lobby pretos, so HUD/botoes, 38-60 FPS.

- **Causa raiz (confirmada na cena)**: `NexusAwarenessGeometry` e
  componente do `FPS_Player` (raiz do player, pai da camera). A rodada
  10 fazia `awareness.gameObject.SetActive(false)` a cada 1s em
  `HideYellowArtifacts`, desligando player+camera; sobrava so o HUD
  IMGUI. O lobby tambem usa a camera do player, por isso o lobby
  tambem ficou preto (sem backdrop/personagem).
- **Correcao**: nunca desativar o host do awareness — so o componente
  e as linhas filhas `Awareness_*`. Trava anti-tela-preta a 1 Hz
  religa `FPS_Player`/camera principal se algo os desativar (morte
  desliga componentes, nao o GameObject). Camera em SolidColor quase
  preto volta pra Skybox (o teal do lobby nao e afetado).
- **Scan de planos pretos mais restrito**: exige material quase preto
  E nome de plano/janela, largura > 2.6m, e nunca esconde cenario do
  lobby nem filho de camera.
- Mantidos da rodada 10: dia claro (sol 2.3, ambiente 1.45, janelas
  azuis, fachadas/asfalto claros), trajetoria fina, viewmodel
  garantido, preset Qualidade mais leve (meta 60 FPS).

### Checklist iPhone/Android — rodada 11
- [ ] Mundo visivel em dia claro; sem cone amarelo no centro
- [ ] Lobby com fundo e personagem; partida com mapa/bots/arma
- [ ] Sem retangulos pretos gigantes nos predios
- [ ] FPS perto de 60; regressao login/modos/treino/granadas

## Rodada 12 - salto de polimento (2026-12-13)

Gilson: "nosso jogo esta muito cru". Camada aditiva `NexusRound12`
(sem editar sistemas existentes, sem desativar player/camera/bot):

- **Mapa**: cover texturizado com collider (caixas de madeira empilhadas,
  containers corrugados azul/laranja, barreiras listradas), sites A/B
  pintados no chao com letra, arvores em floreiras e cones nas ruas.
  Decor estatico em batch; materiais compartilhados.
- **Bots**: detalhe no soldado procedural (joelheiras, luvas, radio com
  antena, faixa de time no capacete/peito, carregador/coronha na arma) e
  placa discreta com callsign + barra de vida sobre a cabeca (some a
  mais de 45m, perto demais ou morto).
- **Viewmodel**: luvas e mangas em todas as armas (faca inclusa),
  animacao de troca (arma sobe) e de recarga (inclina) aditivas sobre o
  bob/recoil existentes, muzzle flash visivel, fumaca leve e capsula
  ejetada com fisica simples (pools, sem alocacao por tiro).
- **Feel/lobby**: indicador de dano direcional (arco vermelho na direcao
  do inimigo mais proximo ao tomar dano) e fade de entrada no lobby.
- **FPS**: sem luz dinamica nova permanente; batch estatico no decor;
  placas com corte de distancia.

### Checklist iPhone/Android - rodada 12
- [ ] Mapa com cover/sites A-B/arvores; sem prop flutuando ou bloqueando spawn
- [ ] Bots com detalhe + nome/vida discretos; cores de time claras
- [ ] Luvas/mangas em todas as armas; troca/recarga animadas
- [ ] Muzzle flash, fumaca e capsula ao atirar; sem artefato no centro
- [ ] Arco de dano direcional ao tomar tiro; fade ao entrar no lobby
- [ ] FPS perto de 60; regressao login/modos/treino/granadas/minimapa

## Rodada 13 - atualizador dentro do app (2026-12-13)

Pedido do Gilson (audio): verificar/baixar atualizacao dentro do jogo,
sem depender de link manual, Android e iOS.

- **Botao ATUALIZAR no lobby** (canto inferior esquerdo) + **secao
  ATUALIZAR nas Configuracoes** (lobby mobile e desktop): consulta a API
  publica de releases do GitHub, compara com a build instalada e mostra
  "Nova versao disponivel: build N" com botao INSTALAR. Verificacao
  automatica silenciosa ao abrir; manual a qualquer momento.
- **Build instalada**: o CI carimba o numero da run na versao do player
  (`0.1.<run>`, `NexusBuildScript.StampCiVersion`; iOS buildNumber e
  Android versionCode idem). Builds antigas sem carimbo: o botao mostra
  a mais nova e nao repete o aviso automatico apos tocar INSTALAR
  (PlayerPrefs), mas a verificacao manual sempre funciona.
- **Android**: INSTALAR abre o link direto do APK; baixa e confirma a
  instalacao no instalador do sistema (1 toque).
- **iOS**: sem SideStore nao instala (sandbox/assinatura Apple) - o
  botao abre `sidestore://install?url=<IPA>` (fallback AltStore e
  "Baixar IPA"), com essa explicacao curta na propria UI.
- Sem mudanca de assinatura/login/Firebase/bundle ID.

### Checklist iPhone/Android - rodada 13
- [ ] Lobby: botao ATUALIZAR visivel, sem cobrir JOGAR/menus
- [ ] Configuracoes: secao ATUALIZAR com build instalada + VERIFICAR
- [ ] Com build nova publicada: aviso + INSTALAR abre SideStore (iOS)
      com o IPA certo / baixa o APK (Android) e confirma no sistema
- [ ] Ja atualizado: "Voce ja esta na build mais nova"
- [ ] Sem internet: mensagem de erro, jogo segue normal

## Rodada 282 - personagens, sem vibracao, atualizador (2026-12-13)

Gilson testou a 281: botao ATUALIZAR apareceu mas meio bugado, pediu
tirar a vibracao tatil e arrumar os personagens, juntando tudo que foi
combinado (plano pre-282).

- **Vibracao removida**: todos os `Handheld.Vibrate()` (tiro, faca,
  lobby) apagados.
- **Personagens** (`NexusRound282`, camada aditiva): capsula vermelha
  restante escondida (so o renderer), nameplate alinhada sobre o
  capacete, soldado procedural no pedestal do lobby quando o operador
  nao aparece, faca com lamina de aco (era verde blocada). Bots ja
  tinham soldado camuflado/arma/animacao das rodadas 8/12.
- **Atualizador**: botao/painel reposicionados pra nao sobrepor a
  barra inferior do lobby; fluxo SideStore/APK mantido.
- Sistemas existentes mantidos: visual dia claro, viewmodel com maos,
  HUD/controles, loja/arsenal/skins, missoes/passe/rank, modos,
  granadas, sons, minimapa, gyro. Meta 60 FPS.
- Assets parados (boneco rigged/GLB fora de Resources, sem importador
  confirmado): nao ativados as cegas; fallback procedural seguro.

### Checklist - rodada 282
- [ ] Sem vibracao ao atirar/clicar
- [ ] Sem capsula vermelha; nameplate sobre a cabeca
- [ ] Personagem visivel no lobby sobre o pedestal
- [ ] Faca de aco na mao; armas com maos
- [ ] Painel ATUALIZAR sem sobrepor o lobby; INSTALAR abre SideStore
- [ ] FPS perto de 60

## Rodada 283 - soldado camuflado de volta, pistola visivel (2026-12-13)

Gilson testou a 282: atualizacao dentro do jogo funcionou, mas o
personagem voltou blocado (humanoide plano verde/colete vermelho) e a
pistola sumiu de novo. Pediu melhorar tudo ja.

- **Personagens** (`NexusRound283`, camada aditiva ligada no
  bootstrap): substitui o visual blocado de fallback (rodada 8) por
  soldado camuflado detalhado - textura camo procedural, membros
  arredondados, capacete/viseira/colete/mochila/fuzil, faixa de time
  (azul aliado, vermelha inimigo), pernas/bracos animados pelo
  movimento. Modelo real carregado (muitos renderers, sem fallback)
  e mantido intacto. Nunca desativa player/camera/bot, so esconde
  renderers do visual antigo.
- **Armas na mao**: garante viewmodel visivel a cada 0,5s - renderers
  religados, escala quebrada normalizada, sem sombra no viewmodel
  (pistola inclusa).
- **Sem vibracao** (removida na 282, continua fora) e meta 60 FPS
  (`targetFrameRate = 60`, materiais compartilhados, scan 0,5s).
- Sem mudanca de assinatura/login/Firebase/bundle ID; nada deletado.

### Checklist - rodada 283
- [ ] Bots soldados camuflados detalhados, sem blocado/colete vermelho
- [ ] Faixa de time legivel; animacao de andar/mirar
- [ ] Pistola e todas as armas visiveis na mao
- [ ] Sem vibracao; atualizador segue funcionando
- [ ] FPS perto de 60; regressao lobby/modos/treino/minimapa

## Rodada 284 (prints 286: lobby vazio, bots palito, pistola verde, retangulos pretos, 53-56 FPS)

- **Personagem original restaurado** (pedido do Gilson: bots/jogadores com o
  mesmo personagem antigo do lobby): bots e lobby sempre nasceram do mesmo
  `botPrefab`; a rodada 8 escondia os renderers do prefab (<4 renderers) e a
  283 construia outro soldado sem religar o original. `NexusRound284` religa
  renderers+Animator originais, esconde so os procedurais R8/R283/R12 e, no
  lobby, religa o operador na layer 5 (unica que a camera do lobby renderiza;
  o fallback R282 ficava na layer 0 e era culled, pedestal vazio).
- Retangulos pretos grandes nos predios viram vidro azul.
- Skin nao pinta mao/luva/manga; pistola em posicao visivel.
- Minimapa raio 30, ate 160 blocos, mais brilhante.
- Governador: downscale a partir de 93% do alvo (53-56 FPS a 100% nunca
  baixava), sombra 32m no Equilibrado. Sem vibracao.

Checklist 284: lobby com operador original no pedestal; bots com o mesmo
personagem do lobby (animacao, sem palito/bloco); pistola+maos visiveis;
sem retangulos pretos; minimapa legivel; FPS ~60; regressao
login/modos/treino/atualizador.


## Rodada 285 (prints build 287)

- Personagem original voltou, mas o procedural verde ficou sobreposto
  (lobby e bots, dois bonecos um dentro do outro).
- Correcao: R282/R283 nao sao mais instanciadas; nova camada
  NexusRound285 desativa as raizes procedurais R8/R283/R12-detail e o
  fallback R282, e mantem um unico grupo de modelo em altura humana
  por bot/lobby (arma e nameplate preservados).
- Faca de aco, nameplate alinhada e capsula vermelha migraram pra R285.
- FPS (30 a 68% no print): alvo salvo de 30 sobe pra 60 uma vez, piso
  de render scale do Qualidade 68% -> 55%, sombra <= 32m, HDR mobile off.
- Checklist: um personagem so no lobby e nos bots, sem boneco verde
  sobreposto, pistola/mãos visiveis, FPS perto de 60, sem vibracao,
  atualizador ok, regressao lobby/modos/treino/minimapa.
