# Marginal Zero Godot

Jogo de corrida/drift em mundo aberto feito em **Godot 4.3+** (build atual com
Godot 4.8), cidade original inspirada em Los Angeles, identidade própria e sem
paywall. Bundle iOS: `com.junior9yz.marginalzero`.

## Sistemas

- `scripts/car_physics_controller.gd` — `RigidBody3D` de 1350 kg, centro de
  massa rebaixado, 4 `RayCast3D` de suspensão, transferência de peso, slip
  longitudinal/lateral, RWD/FWD/AWD, diferencial, freio de mão, contraesterço,
  curva de torque 1000–8500 RPM e câmbio automático/manual de 6 marchas.
- `scripts/car_tuning_garage.gd` — upgrades, sliders de suspensão/cambagem/
  aderência/offset/relação final, body kits, pintura metálica/perolizada,
  rodas, faróis, neon, JSON em `user://car_setup.json` e câmera orbital.
- `scripts/street_camera_rig.gd` — atraso angular no drift, FOV por
  velocidade/nitro, shake e vistas externa/capô/para-choque.
- `scripts/car_audio_vfx.gd` — motor, pneu, blow-off, estalos, fumaça
  `GPUParticles3D` e marcas de pneu reutilizáveis.
- `scripts/street_world_systems.gd` — streaming de chunks, `Area3D` de
  checkpoint/drift/radar/posto e tráfego em `Path3D` com `RayCast3D`.
- `scripts/mobile_racing_hud.gd` — minimapa circular, conta-giros, km/h,
  marcha, boost/nitro, drift e `TouchScreenButton` multi-touch.
- `scripts/main.gd` — monta cidade, lobby/garagem/personagem e conecta tudo.

Guia de árvore de nós e Inspector: `docs/ARQUITETURA_GODOT.md`.
Créditos e licenças: `assets/CREDITOS.md`.

## Controles

- Touch: direção, GAS, FREIO/ré, DRIFT, NITRO, câmera, farol e pausa.
- Teclado: W/A/S/D ou setas, Espaço = freio de mão, Shift = nitro,
  Q/E = marchas no manual, G = câmbio, C = câmera, L = farol.

## Visual

Renderer Mobile, 1920×1080, escala 3D 100%, MSAA, anisotrópico, sombras 4096,
`WorldEnvironment` com ACES, glow, neblina e céu de pôr do sol. Texturas PBR
4K CC0 em asfalto/calçada/concreto/fachada, modelos Kenney CC0 e faixas viárias
em `MultiMesh`. Chunks distantes são ocultados para mirar 60 FPS no iPhone;
o FPS real só é confirmado no aparelho.
