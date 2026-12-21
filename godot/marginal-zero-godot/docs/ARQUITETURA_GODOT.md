# Marginal Zero — arquitetura Godot 4.3+

Cidade original inspirada em Los Angeles, identidade própria, sem paywall. O jogo
monta a cena por código em `scripts/main.gd`, mas física, tuning/garagem, câmera,
áudio/VFX, mundo/eventos/tráfego e HUD vivem em módulos próprios.

## Árvore de nós em tempo de execução

```text
Main (Node3D, main.gd)
├── WorldEnvironment (glow suave, ACES, neblina, céu pôr do sol)
├── DirectionalLight3D (sol baixo, sombras)
├── Chunk_* (Node3D registrados no streaming)
│   ├── prédios/lojas/palmeiras/props
│   └── StaticBody3D de prédios e limites
├── KazeCoupe34 (RigidBody3D, car_physics_controller.gd)
│   ├── CollisionShape3D (caixa da carroceria)
│   ├── RayCast3D_FL/FR/RL/RR (suspensão)
│   ├── Visual (Node3D)
│   │   ├── modelo GLB CC0
│   │   ├── rodas dianteiras/traseiras (pivô + spinner)
│   │   ├── SpotLight3D esquerdo/direito
│   │   └── OmniLight3D de neon inferior
│   └── CarAudioVfx (Node3D, car_audio_vfx.gd)
├── CarTuningGarage (Node, car_tuning_garage.gd)
├── StreetWorldSystems (Node3D, street_world_systems.gd)
│   ├── Area3D de checkpoints/drift/radar/posto
│   └── Path3D/PathFollow3D/RayCast3D do tráfego
├── StreetCameraRig (Camera3D, street_camera_rig.gd)
└── MobileRacingHud (CanvasLayer, mobile_racing_hud.gd)
```

## Scripts e Inspector

### `car_physics_controller.gd`
Anexado ao `RigidBody3D` do carro. Valores iniciais: massa `1350 kg`, centro de
massa rebaixado, tração `RWD`, suspensão firme de rua, aderência alta com queda
progressiva no slip, câmbio automático de 6 marchas, curva de torque de
1000 a 8500 RPM e assistência de contraesterço moderada para touch.

### `car_tuning_garage.gd`
Nó filho de `Main`. Guarda níveis de peças e sliders, aplica no carro/física,
alterna pintura/body kit/rodas/faróis/neon, salva `user://car_setup.json` e
controla a câmera orbital da garagem.

### `street_camera_rig.gd`
Anexado à `Camera3D`. Vista externa inicial, atraso angular no drift, FOV por
velocidade/nitro, shake curto e vistas externa/capô/para-choque.

### `car_audio_vfx.gd`
Filho do carro. Motor, pneu, blow-off e estalos gerados em código; fumaça
`GPUParticles3D` e marcas de pneu reutilizáveis por pool.

### `street_world_systems.gd`
Filho de `Main`. Streaming de chunks, `Area3D` de sprint/drift/radar/posto e
tráfego em `Path3D` com `RayCast3D` frontal.

### `mobile_racing_hud.gd`
`CanvasLayer` raiz do HUD de direção: minimapa circular, conta-giros,
velocímetro, marcha, boost/nitro, drift e `TouchScreenButton` multi-touch.

## Visual noturno/mobile

- Renderer Mobile, escala 3D 100%, MSAA 3D e anisotrópico altos.
- `WorldEnvironment`: ACES, glow/bloom suave, neblina atmosférica e céu de pôr
  do sol; asfalto PBR CC0 com normal/roughness para reflexo molhado leve.
- Sombras direcionais 4096 e poucos `OmniLight3D`/`SpotLight3D` com sombra.
- Chunks distantes são ocultados; props usam distância de visibilidade.

## Assets, importação e performance

- Texturas PBR reais de 4096×4096 em `assets/textures_4k/`: Color, NormalGL e
  Roughness de asfalto, calçada, concreto e fachada. Importação VRAM Compressed
  com mipmaps para ETC2/ASTC no iOS; asfalto molhado com roughness ~0.42.
- Kenney CC0 em `assets/kenney/`: City Kit Commercial, City Kit Suburban,
  City Kit Roads e Car Kit. GLBs importados com LODs e tangents; tráfego usa
  os carros sem marca e a cidade usa skyline, casas e props de rua.
- Faixas brancas/amarelas da cidade são dois `MultiMesh` (um draw call cada);
  prédios/props repetidos ficam em chunks com streaming por distância.
- Alvo de projeto: menos de 80 draw calls na vista de direção e 60 FPS. Isso é
  meta de otimização, não medição: draw calls variam com a vista e o FPS final
  precisa do teste no iPhone.
- Licenças e fontes de cada asset: `assets/CREDITOS.md`. Nenhum asset ripado,
  de marca ou de outro jogo entra no projeto.
