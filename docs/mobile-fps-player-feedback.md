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
