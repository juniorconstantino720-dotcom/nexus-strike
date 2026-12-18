# Nexus Strike — Fase 0: tabela de consolidação (build 331)

Fonte: só texto dos 73 `.cs` em `Assets/Scripts` (nada executado). "Morta" = sem
`RuntimeInitializeOnLoadMethod` e sem `AddComponent`/referência nos 73 `.cs`;
cena/prefab não foram fornecidos, então confirmar GUID serializado na cena
antes de deletar qualquer "morta".

Legenda de decisão:
- **MANTER** — dono atual/único da função; fica (no máximo renomear depois).
- **ABSORVER** — efeito útil, mas migra para o dono certo (Visuals/mapa/HUD/
  viewmodel/bootstrap) e a camada some. Até absorver, continua ativa.
- **CONGELAR** — morta, revertida, duplicada ou corretiva de camada que vai
  sair; não mexer mais, remover junto com a causa.

## Como as camadas nascem (fato central)

- `NexusStandoffBootstrap` (`RuntimeInitialize`, AfterSceneLoad) instancia:
  `NexusStandoffHUD`, `NexusWeaponSystem` (no GO do `FPSWeapon` da cena),
  **Round7Overlay, 8, 10, 12, 284, 285** — e desliga o `NexusMatchTestHUD`.
  Comentário dele confirma: 282/283 não são mais instanciadas.
- **291, 295, 297, 299, 300, 304, 306, 309, 316, 317, 320–324, 329, 330** têm
  `RuntimeInitialize` próprio (AfterSceneLoad). Unity **não garante ordem**
  entre eles: é por isso que regrades (297/299/300/317/324/329), backdrops de
  lobby (320/324/329/330) e guardas de viewmodel brigam entre si a cada build.
- **282, 283, 326**: mortas no texto (326 é classe vazia de propósito).

## Tabela — camadas NexusRound* (26)

| Camada | Linhas | O que mexe | Nasce como | Decisão | Justificativa curta |
|---|---|---|---|---|---|
| NexusRound7 (+Overlay) | 363 | Números de dano flutuantes, flash/cegueira, glow 5-kill, treino; overlay OnGUI (quick-switch, painel treino) | Bootstrap (`NexusRound7Overlay`) | **ABSORVER** | API é chamada por FPSWeapon/granada/bot/HUD — absorver p/ HUD/GameFeel mantendo fachada; OnGUI duplica HUD principal |
| NexusRound8 | 464 | Texturas fachada/asfalto, rua/postes, soldado de cubos p/ bot sem modelo, trim de sombra | Bootstrap | **ABSORVER** | Textura/rua → Visuals; soldado cubo é a origem do "verde" (284/285) — essa parte congelar/remover, não absorver |
| NexusRound10 | 197 | Limpeza: artefatos amarelos, planos pretos, viewmodel visível 1 Hz, reforço de luz | Bootstrap | **CONGELAR** | Corretiva duplicada por 291/306/309; artefato se corrige na origem, não com scan eterno |
| NexusRound12 | 811 | Props de mapa (caixas/containers/cones/árvores), detalhe bots + nameplate HP, luvas/balanço viewmodel, muzzle/fumaça/cápsula, dano direcional OnGUI | Bootstrap | **ABSORVER** | Maior camada antiga; cada bloco tem dono (mapa/bots/HUD/viewmodel/FX) — fatiar por bloco |
| NexusRound282 | 208 | Cápsula vermelha, nameplates, pedestal lobby, faca verde, soldado fallback lobby | **Morta** (bootstrap não instancia) | **CONGELAR** | Recriava procedural sobreposto; já desligada de propósito |
| NexusRound283 | 282 | Soldado camuflado procedural substituindo fallback da 8, viewmodel visível | **Morta** (bootstrap não instancia) | **CONGELAR** | Idem 282; personagem original voltou via 284/285 |
| NexusRound284 | 255 | Restaura personagem original (bots+lobby), retângulos pretos, viewmodel | Bootstrap | **ABSORVER** | Necessária hoje; destino é spawner/LobbyCharacter nascerem certos sem restauração |
| NexusRound285 | 335 | Garante UM personagem só (desativa raízes procedurais 8/283/12/282), plate, lobby, faca, cápsulas | Bootstrap | **ABSORVER** | Idem 284 — não desligar antes de absorver, senão volta o boneco duplo |
| NexusRound291 | 218 | Sombra de contato bots, remove beacon/anel arcade e debug amarelo, shadow LOD, nameplate >38 m some | RuntimeInitialize | **ABSORVER** | Limpeza/LOD → Visuals+performance; distância nameplate → HUD |
| NexusRound295 | 314 | Mapa vielas bege 3 rotas (paredes/caixas/barris/toldos c/ colisão), letras A/B, luz quente, viewmodel | RuntimeInitialize | **ABSORVER** | Geometria de mapa → dono do mapa; risco: parede com colisão fora do dono trava bot |
| NexusRound297 | 341 | Tiling textura escala mundo, recolor caixas/árvores, vidro, orçamento FPS (sombra/MSAA) | RuntimeInitialize | **ABSORVER** | Duplica 299/300; perf → bootstrap/performance, material → Visuals |
| NexusRound299 | 380 | Texturas procedurais fachada/viela/calçada/asfalto, reaplica se outra camada trocar | RuntimeInitialize | **ABSORVER** | Série de superfícies 297→299→300→324→329 se sobrescrevendo; fica só a versão final no Visuals |
| NexusRound300 | 411 | Superfícies grão fino/baixo contraste, dessatura, fill light câmera, tint bots | RuntimeInitialize | **ABSORVER** | Idem 299; fill light é o item que mais vale preservar |
| NexusRound304 | 393 | Animação procedural viewmodel: sacar/trocar/recarregar/ADS/recoil/sway/bob/inspecionar/ferrolho AWP/swing faca (só transform, LateUpdate) | RuntimeInitialize | **MANTER** | Dono de facto único da animação, sem OnGUI, sem ligar/desligar renderer; futuro renomear p/ ViewmodelAnimator |
| NexusRound306 | 140 | Guarda anti-regressão: lobby sem disco/painel, armas Meshy sem procedural verde, esconde verde gigante, FPS | RuntimeInitialize | **ABSORVER** | Guardas → donos (LobbyCharacter/MeshyAssets); scan some quando origem não regride mais |
| NexusRound309 | 178 | Warmup shaders, luz/mapa, viewmodel sem sombra, teto custo, crosshair + aviso munição baixa OnGUI | RuntimeInitialize | **ABSORVER** | Crosshair/low-ammo duplicam StandoffHUD; qualidade → performance |
| NexusRound316 | 254 | Movimento rápido, streaks sprint, vinheta ADS/sniper, flash dano/HP baixo, passos, banner rodada, dica, céu — overlays OnGUI | RuntimeInitialize | **ABSORVER** | Movimento → player, céu → Visuals, overlays → HUD (duplica dano/HP do StandoffHUD) |
| NexusRound317 | 572 | Golden hour, skyline, ruas, props industriais, materiais, acento time bots, bússola+vinheta OnGUI, fill viewmodel | RuntimeInitialize | **ABSORVER** | Regrade conflita 324/329; bússola/vinheta → HUD |
| NexusRound320 | 498 | Palco lobby girando, bandeiras A/B, poeira, lâmpadas, faixa bots, HUD killstreak/missão/recompensa OnGUI, áudio ambiente, dicas | RuntimeInitialize | **CONGELAR** | Gerou regressões corrigidas em 321/322 (rosa, FPS 30, FX gigante); absorver só áudio/banner se Gilson aprovar |
| NexusRound321 | 263 | Corretiva da 320: partículas rosa, bot verde, árvores, plates fora login/lobby, dicas | RuntimeInitialize | **CONGELAR** | Some junto com a 320; plate fora do lobby já coberto pela 323 |
| NexusRound322 | 242 | Otimização, mata FX gigante (fumaça/muzzle), cover variado no meio do mapa | RuntimeInitialize | **ABSORVER** | Tetos de FX/perf → performance/FX dono; cover → mapa |
| NexusRound323 | 113 | Estado de tela (login/lobby sem HUD partida), lobby econômico, batching props, anti-magenta | RuntimeInitialize | **ABSORVER** | Screen-state é a guarda que falta no dono (bootstrap/HUD) — absorver primeiro, é a chave anti-HUD-no-login |
| NexusRound324 | 544 | Backdrop lobby pôr-do-sol sem personagem, mapa regraduado, sites A/B, armas metálicas, vinheta HUD OnGUI, mecânica (velocidade/pulo/gravidade) | RuntimeInitialize | **ABSORVER** | Backdrop superado por 329/330 e regrade por 329; mecânica → player; absorver só o que sobrevive |
| NexusRound326 | 10 | Nada — classe vazia, revertida na 328 (lobby laranja/mapa lavado/arma laranja) | **Morta** (sem Boot) | **CONGELAR** | Arquivo diz "não reativar"; deletar na limpeza |
| NexusRound329 | 534 | Direção realista atual: mapa luz neutra, fachada concreto/vidro, cover cores reais c/ colisão, faixa bots, viewmodel fosco, teto partículas/sombras, backdrop lobby, vinheta OnGUI | RuntimeInitialize | **ABSORVER** | É a referência visual vigente do mapa — vira o padrão do Visuals/mapa; backdrop já superado pela 330 |
| NexusRound330 | 181 | Backdrop hangar do lobby (profundidade, pilares, piso reflexo, feixes), sem personagem/neon | RuntimeInitialize | **MANTER** | Dono atual e único do backdrop do lobby; absorver p/ LobbyCharacter só depois de aprovado no aparelho |

Resumo: **MANTER 2** (304, 330) · **ABSORVER 18** · **CONGELAR 6** (10, 282,
283, 320, 321, 326). Nenhuma ABSORVER deve ser desligada antes do efeito
existir no dono — especialmente 284/285 (personagem) e 323 (HUD fora do login).

## Dois lobbies

| Arquivo | Linhas | Papel | Nasce como | Decisão |
|---|---|---|---|---|
| `UI/NexusLobbyUI.cs` | 962 | **Controlador**: `Initialize(behaviours)` pausa gameplay, cria `NexusLobbyCharacter`, `LaunchMode/StartMatch/ReturnToLobby/PauseGameplay/SignOut`, abas desktop (arsenal/carreira/loja/passe/perfil/settings/HUD editor) | `NexusAccountUI` instancia pós-login (`AddComponent` + `Initialize`) | **MANTER** — dono do estado/fluxo; OnGUI dele já retorna cedo se shell mobile ativo |
| `UI/NexusMobileLobbyUI.cs` | 1708 | **Shell mobile**: apresentação CoD/Standoff (header, cards de modo, PLAY, nav inferior, missões/eventos/passe/operadores/armas/loja/settings/perfil); `StartMatch()` → `owner.LaunchMode(...)` | `NexusLobbyUI.Initialize` instancia se mobile ou largura < 900, `Initialize(this)` | **MANTER** como apresentação; **absorver duplicação interna**: loja/armas/settings/perfil existem desenhados nos dois (962+1708 linhas) — dados/ações devem ficar só no controlador |

Não são dois lobbies concorrentes: é controlador + casca. O risco é duplicação
de telas/dados entre eles, não briga de instância.

## Duas armas

| Arquivo | Linhas | Papel | Nasce como | Decisão |
|---|---|---|---|---|
| `Combat/FPSWeapon.cs` | 489 | **Base de tiro**: `Update/FireShot` raycast, dano por região+falloff, wallbang, ammo/reserva, reload, spread/recoil handling, tracer/impacto/muzzle | Cena (bootstrap só faz `FindObjectOfType`) | **MANTER** — único dono do disparo |
| `Combat/NexusWeaponSystem.cs` | 804 | **Inventário/viewmodel**: 6 visuais (rifle/pistola/sniper/faca/SMG/shotgun), perfis por slot, skins/stickers/charms, troca 1-4/roda/mobile; `Apply()` escreve dano/ammo/fireRate/range no `FPSWeapon` e desliga ele no slot faca (melee) | Bootstrap adiciona no mesmo GO do `FPSWeapon` | **MANTER** — fronteira clara: sistema escolhe/configura, FPSWeapon atira. Absorver nele só as guardas de viewmodel das rounds (10/306/309) |

## HUDs

| Arquivo/camada | Linhas | Papel | Estado | Decisão |
|---|---|---|---|---|
| `UI/NexusStandoffHUD.cs` | 1133 | **HUD principal**: scoreboard, killfeed, HP, arma/munição, crosshair, minimapa, buy menu, pausa, scope, dano/respawn/economia/granada | Bootstrap instancia | **MANTER** — destino de todos os overlays absorvidos |
| `UI/NexusMatchTestHUD.cs` | 61 | HUD de desenvolvimento/validação de rodada | **Desligado**: bootstrap `oldHud.enabled = false`; lobby/account excluem ele do pause/resume | **CONGELAR** — já morto na prática; deletar junto com as referências de exclusão |
| Overlays OnGUI das rounds | — | 7 (dano/flash/treino), 12 (dano direcional), 309 (crosshair/low-ammo), 316 (dano/ADS/banner/dica), 317 (bússola/vinheta), 320 (killstreak/missão/dicas), 321 (dicas), 324/329 (vinheta) | RuntimeInitialize/bootstrap | **ABSORVER** p/ StandoffHUD (exceto 320/321: CONGELAR com a camada) — hoje são até 9 OnGUI disputando a tela sem ordem garantida, origem clássica de HUD no login/lobby e dica sobre a vida |

## Ordem sugerida p/ Fase 1 (sem executar nada ainda)

1. Congelar/deletar mortas confirmadas na cena: 282, 283, 326, MatchTestHUD.
2. Absorver 323 (screen-state) p/ bootstrap/HUD — trava HUD fora de partida.
3. Absorver 284/285 p/ spawner/LobbyCharacter; depois 8/10/306 guardas somem.
4. Uma regrade só: 329 vira padrão Visuals; 297/299/300/317/324 saem.
5. Overlays OnGUI → StandoffHUD; 304/330 ficam como donos nomeados.

## Entrega 332 (o que foi feito nesta build)

- Fase 1: `NexusBootstrap` dono unico de ambiente (fog/ambiente 329), qualidade
  (1 luz pixel, sombra 24m Low 1 cascata, lod 0.8) e FPS por tela (login/lobby
  30, partida alvo do usuario >=60), reaplicado apos a subida das camadas e em
  troca de tela. Registro central de referencias. Cache de materiais +
  anti-magenta em duas passadas (sem scan por frame).
- Fase 2: estado unico Login/Lobby/Partida; `NexusStandoffHUD` so desenha em
  Partida; `NexusMatchTestHUD` congelado. Lobby = controlador NexusLobbyUI +
  shell NexusMobileLobbyUI (nao concorrentes). Arma = FPSWeapon (tiro) +
  NexusWeaponSystem (inventario/viewmodel), fronteira mantida.
- Fase 3 (fatia): `NexusCanvasUI` Canvas/uGUI safe-area assume vinheta/faixa
  do lobby e aviso de vida baixa; OnGUI de vinheta 324/329 desligado.
  Lobby/HUD completos seguem IMGUI — migracao total exige teste no aparelho
  por tela, nao foi fingida nesta build.
- Fase 4: donos unicos + registro + cache de materiais; governor so render
  scale. Scans das camadas antigas continuam (absorver por bloco depois).
- Fase 5: `NexusSave` JSON versionado com migracao das chaves PlayerPrefs
  conhecidas (sem apagar o legado); adotado no NexusMobilePerformance.
  Conta/login fora do save de proposito.
- Congeladas: 282/283 (mortas, marcadas), 326 (ja vazia), MatchTestHUD.
  Nenhum asset deletado, nenhuma camada nova de rodada.
