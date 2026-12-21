# Marginal Zero Godot (teste)

Projeto Godot 4.x simples para abrir no **GoDoEditor** (Godot 4.8 no iPhone):
cidade 3D noturna, carro dirigível com drift básico, câmera atrás do carro,
faróis acesos e HUD touch.

## Como abrir no GoDoEditor (passo a passo)

1. Baixe o arquivo **marginal-zero-godot.zip**.
2. Abra o app **Arquivos** do iPhone e ache o zip em **Downloads** (ou Recentes).
3. Toque no zip para **descompactar**. Vai aparecer a pasta **marginal-zero-godot**.
4. Abra o **GoDoEditor**.
5. Toque em **Importar** (no topo da tela de Projetos).
6. Escolha a pasta **marginal-zero-godot** — é a pasta que tem o arquivo
   **project.godot** dentro. Se o app pedir um arquivo, escolha o
   **project.godot**.
7. O projeto **Marginal Zero Godot** aparece na lista. Toque nele e depois
   em **Open** (ou **Abrir**).
8. Com o projeto aberto, toque em **Executar** (botão de play) para jogar.
   Vire o iPhone deitado (paisagem).

## Controles

- **ACELERA** — acelera
- **FREIO** — freia; segurando parado, dá ré
- **◀ ▶** — direção
- **DRIFT** — segure junto com a direção para deslizar de lado
- No teclado (se testar no PC): W/A/S/D ou setas, Espaço = drift

## Como editar

- A cena principal é **main.tscn** (só um nó `Main`).
- Todo o jogo está em **scripts/main.gd**: cidade, carro, física de drift,
  câmera e HUD são gerados por código; o carro é o GLB CC0 em `assets/` (ver `assets/CREDITOS.md`).
- Para mudar a cor do carro, procure `var paint` em `_build_car()`.
- Para deixar o carro mais rápido, mude `MAX_SPEED` e `ACCEL` no topo.
- Para mudar o tamanho da cidade, mexa nos `range(-4, 5)` de `_build_city()`.

## Estrutura

```
marginal-zero-godot/
├── project.godot      <- arquivo do projeto (é ele que o Importar procura)
├── main.tscn          <- cena principal
├── scripts/
│   └── main.gd        <- todo o código do jogo
└── README.md          <- este arquivo
```


Cidade original inspirada em Los Angeles: centro alto, bairros baixos, palmeiras, orla/pier, colinas com letreiro MARGINAL, posto e avenidas largas. Padroes de jogos de corrida iOS, sem assets/nomes de outro jogo.
