# MVMaui

Projeto-modelo em .NET MAUI (genérico, sem marca de cliente) — ver o documento de modelagem completo para contexto de arquitetura e o mapa de módulos/telas.

## O que já existe nesta primeira versão

- Projeto MAUI limpo, projeto único, alvo Android + iOS + Windows (`net10.0-android`, `net10.0-ios`, `net10.0-windows10.0.19041.0`).
- MVVM com `CommunityToolkit.Mvvm` e navegação via `Shell`.
- Banco local SQLite (`sqlite-net-pcl`), criado automaticamente na primeira execução em `FileSystem.AppDataDirectory`.
- **Tela de Login** funcional: valida usuário/senha, autentica contra a tabela `Usuario` local.
- Usuário de teste criado automaticamente na primeira execução (ver `Data/DatabaseService.cs`): login `teste`, senha `1234`. Remover esse seed assim que o módulo de Sincronização existir.

## Como rodar

1. Abra `MVMaui.sln` no Visual Studio 2022 (Windows).
2. Deixe o NuGet restaurar os pacotes na primeira abertura.
3. Escolha o alvo (Windows Machine, ou um emulador/dispositivo Android) na barra de execução e aperte F5.
4. Na tela de Login, use `teste` / `1234`.

Para rodar no iPad, é necessário parear este Visual Studio com um Mac com Xcode instalado (recurso "Pair to Mac" do próprio VS2022).

## O que falta (próximos passos)

Seguindo o modelo combinado de "telas primeiro, infra depois" — o próximo módulo a implementar entra aqui, tela por tela, conforme o documento de modelagem (seção "Módulos e telas"). Cada tela nova só adiciona a infraestrutura que ela realmente precisa.

## Decisões e simplificações desta primeira versão (vale revisar)

- Sem abstração de serviço de diálogo/navegação — o `LoginViewModel` chama `Shell.Current.DisplayAlert` diretamente. Simples de propósito; se isso incomodar a manutenção mais adiante, dá pra introduzir uma interface fina.
- Sem fontes customizadas nem imagens de marca — usa fonte padrão do sistema e um ícone/splash placeholder genérico (`Resources/AppIcon`, `Resources/Splash`). Trocar pela identidade visual de cada cliente quando este modelo for replicado.
- Sem Mac Catalyst como alvo (só Android, iOS e Windows, conforme combinado).
- `WindowsPackageType` está como `None` (roda "solto" no Windows, sem empacotamento MSIX) — mais simples para desenvolver. Trocar para empacotado quando for hora de distribuir.
