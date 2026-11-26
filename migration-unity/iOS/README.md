# Nexus Strike — iOS

Esta pasta é o destino de organização da implementação iOS nativa.

## Implementação atual
- Swift, SwiftUI e RealityKit.
- iOS mínimo: 16.0.
- Bundle ID: com.nexusstrike.game.
- Pipeline atual: Codemagic + XcodeGen, com `codemagic.yaml` e `project.yml` na raiz.

## Nota de migração
O código iOS existente permanece temporariamente nos caminhos atuais da raiz (`Sources/`, `Resources/`, `project.yml` e `codemagic.yaml`). Não mover esses arquivos ainda: o workflow de build depende desses caminhos. A migração física para esta pasta deve ser feita junto com a atualização e validação do pipeline Codemagic.
