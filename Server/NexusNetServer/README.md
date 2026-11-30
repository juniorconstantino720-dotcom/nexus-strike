# NEXUS STRIKE - Servidor de Deathmatch Online

Servidor UDP leve, sem dependencias, para partidas **mata-mata** entre jogadores reais.
O login do jogo (Unity Account/Firebase) continua local: o servidor recebe apenas o nome de exibicao.

## Requisitos
- .NET 11 (ou superior)
- PC na mesma rede Wi-Fi dos iPhones

## Rodar

```powershell
cd Server/NexusNetServer
dotnet run --project NexusNetServer.csproj
```

Para usar outra porta:

```powershell
dotnet run --project NexusNetServer.csproj -- 7777
```

O console mostra algo como:

```text
[NEXUS STRIKE] Servidor UDP ouvindo na porta 7777
[NEXUS STRIKE] Compartilhe o IP desta maquina com os jogadores.
```

## Conectar no iPhone

1. No jogo: faca login normalmente.
2. Lobby → **JOGAR** → selecione **ONLINE**.
3. No campo de IP, coloque o IP do PC (ex.: `192.168.1.10`).
4. Porto: `7777`.
5. Toque em **INICIAR PARTIDA**.

Se o iPhone estiver em rede celular, use um servidor com IP publico e libere a porta UDP no roteador/firewall.

## Controles de partida
- Bunny hop: segure **Espaco**
- Slide: **Alt** (ou botao direito do gamepad)
- Mira personalizavel: menu **MENU** no jogo
- Minimapa: canto superior esquerdo da tela
