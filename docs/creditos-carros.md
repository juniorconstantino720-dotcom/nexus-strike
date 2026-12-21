# Créditos dos carros — Marginal Zero

Todos os carros da garagem são liberáveis jogando, sem paywall. Nomes no jogo
são originais; nenhum logotipo/marca licenciada nem arte de filme/jogo é usada.

| Carro no jogo | Modelo original | Autor | Licença | Fonte |
|---|---|---|---|---|
| Kaze Coupe 34 (inicial, estilo cupê japonês anos 90) | 1990s Tuner Coupe | Mint | CC0 1.0 | https://mint.gg/free-3d-models/1990s-tuner-coupe |
| Vetor Hatch S | Sport Hatchback (Car Kit) | Kenney, via Mint | CC0 1.0 | https://mint.gg/free-3d-models/sport-hatchback |
| Kubo Sedan Turbo | Green Sedan Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/green-sedan-car |
| Brisa Roadster | 1960s British Roadster | Mint | CC0 1.0 | https://mint.gg/free-3d-models/1960s-british-roadster |
| Kubo Kei Van | Japanese Kei Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/japanese-kei-car |
| Rampa Drift GT | GT Race Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/gt-race-car |
| Zero Coupe 70 | 1970s Japanese Coupe | Mint | CC0 1.0 | https://mint.gg/free-3d-models/1970s-japanese-coupe |
| Azul GT Realista | Blue Sports Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/blue-sports-car |
| Preto GT Realista | Black Sports Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/black-sports-car |
| Gran Turismo MZ | Grand Tourer Coupe | Mint | CC0 1.0 | https://mint.gg/free-3d-models/grand-tourer-coupe |
| Super 90 Realista | 1990s Supercar | Mint | CC0 1.0 | https://mint.gg/free-3d-models/1990s-supercar |
| Hiper Eletrico MZ | Electric Hypercar | Mint | CC0 1.0 | https://mint.gg/free-3d-models/electric-hypercar |

Personagem Piloto MZ e pedestres: procedurais proprios do jogo, sem asset
de terceiros. Modelos realistas novos conferidos na pagina da Mint
(licenca CC0 1.0, uso comercial permitido, sem atribuicao obrigatoria;
credito mantido aqui e na source).

Otimização para iPhone: textura difusa reduzida para 1024, ORM para 512,
normal map removido; GLBs resultantes entre ~0,20 MB e ~1,0 MB
(2.088–19.946 triângulos), carregados com glTFast a partir de
`Assets/Resources/Cars/*.txt` (base64), mesmo padrão do Nexus Strike.
Faixas prata/azul do carro inicial são geometria própria do jogo.

Modelos estilo R34 encontrados no Sketchfab com CC BY eram rips de jogo
(Need for Speed) com marca licenciada, por isso não foram usados.

## Build 0.1.5 — carros e personagens novos

| Carro no jogo | Modelo original | Autor | Licença | Fonte |
|---|---|---|---|---|
| Vermelho GT MZ | Red Sports Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/red-sports-car |
| Branco GT MZ | White Sports Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/white-sports-car |
| Laranja GT MZ | Orange Sports Car | Mint | CC0 1.0 | https://mint.gg/free-3d-models/orange-sports-car |

Personagens rigados e animados (Piloto MZ, pedestres e mecânico):
"Low Poly Characters: Rigged & Animated 3D People", de Kayque Rotondo
(kkyqr), licença CC0 1.0, uso comercial permitido sem crédito obrigatório.
Fonte: https://kkyqr.itch.io/low-poly-characters-rigged-animated e
https://github.com/kayquer/low-poly-characters-rigged-animated
Modelos usados: rally_driver_man_01, crowd_spectator_man_blue_tshirt,
crowd_spectator_woman_pink_tshirt e crowd_mechanic_man_navy_overalls
(19 ossos, clips parado/andar/acenar entre outros), em
`Assets/Resources/People/*.txt` (base64, glTFast).

Mixamo exige login Adobe para baixar, por isso não foi usado; a alternativa
licenciável equivalente acima entrou no lugar. Nenhum asset do Meshy foi
usado nesta build.

## Build 0.1.7 — cidade, props, personagens e tráfego novos

Assets Kenney, licença CC0 1.0, crédito mantido por cortesia:
- City Kit (Commercial): Building A, Building E, Building Skyscraper A — https://kenney.nl/assets/city-kit-commercial
- City Kit (Suburban): Tree Large, Planter — https://kenney.nl/assets/city-kit-suburban
- City Kit (Roads): Light Curved, Road Sign Street, Construction Cone, Construction Barrier, Dumpster — https://kenney.nl/assets/city-kit-roads
- Racing Kit: Grandstand Covered, Pits Garage, Flag Checkers — https://kenney.nl/assets/racing-kit
- Car Kit: Taxi, Police, Van, Delivery (tráfego da cidade) — https://kenney.nl/assets/car-kit
- Mini Characters: Character Female A/C, Character Male A/C (pedestres animados) — https://kenney.nl/assets/mini-characters

Modelos em `Assets/Resources/Props/*.txt`, `Cars/taxi-mz.txt`,
`Cars/patrulha-mz.txt`, `Cars/van-mz.txt`, `Cars/entrega-mz.txt` e
`People/kenney-*.txt` (GLB base64, glTFast).
