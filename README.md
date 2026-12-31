<p align="center"><img src="assets/icone.png" width="180" alt="Ícone do Hexa4"></p>

<h1 align="center">Hexa4</h1>

<p align="center"><b>Escolha o jogo. Ajuste o controle. Jogue.</b><br>
Emulador de Nintendo 64 para Windows, simples e em português.</p>

<p align="center">Criado e mantido por <a href="https://github.com/MuriloToshi">MuriloToshi</a></p>

<p align="center"><a href="README.en.md">English</a> · <b>Português (Brasil)</b></p>

<p align="center">
  <img src="https://img.shields.io/badge/plataforma-Windows%20x64-0b4fc4" alt="Windows x64">
  <img src="https://img.shields.io/badge/C%23-.NET%20Framework%204-ffd60a" alt="C# .NET Framework 4">
  <img src="https://img.shields.io/badge/motor-Mupen64Plus%202.6.0-ff3b30" alt="Mupen64Plus 2.6.0">
  <a href="../../actions/workflows/compilar.yml"><img src="../../actions/workflows/compilar.yml/badge.svg" alt="Compilação"></a>
</p>

> [!IMPORTANT]
> **O Hexa4 é apenas um emulador. Ele não fornece, não inclui e não indica onde baixar ROMs ou jogos.**
> Use somente cópias que você tem o direito de usar.

## O que ele faz

| | |
| --- | --- |
| 📚 **Biblioteca** | Busca, favoritos, região, tempo jogado e última partida |
| 📦 **Formatos** | `.z64`, `.n64`, `.v64` e `.zip`, inclusive arrastando para a janela |
| 🎮 **Controles** | Até 4 jogadores, teclado ou controle, com Memory Pak e Rumble Pak |
| 🖥️ **Gráficos** | Resolução, tela cheia, 4:3 ou 16:9, suavização, V-Sync e FPS |
| 💾 **Saves** | As 5 últimas cópias de segurança |
| ⏯️ **Continuar** | Volte exatamente de onde parou |
| 🖼️ **Capas** | Grade com as imagens que você escolher |
| 🐢 **PC fraco** | Ajustes leves com um toque, com escolha por jogo |
| 🕹️ **Cheats** | Menu por jogo, com a base do Mupen64Plus |
| 🎨 **Visual** | Tema claro inspirado no macOS |

## Comece a jogar

**Requisitos:** Windows 64 bits com .NET Framework 4.

1. Na aba [**Releases**](../../releases), baixe o arquivo `Hexa4-...-windows-x64.zip`.
2. Extraia tudo para uma pasta.
3. Abra o `Hexa4.exe`, clique em **Abrir**, escolha o jogo e clique em **Jogar**.

Se o Windows mostrar "O Windows protegeu o computador", é porque o programa não tem assinatura digital: **Mais informações > Executar assim mesmo**.

## Atalhos durante o jogo

| Tecla | Ação |
| --- | --- |
| Segurar `Esc` (1 s) | Salvar o ponto e sair |
| `Alt` + `Enter` | Alternar tela cheia |
| `F5` | Salvar estado |
| `F7` | Carregar estado |

Os saves ficam em `dados\saves` e o registro de erros em `dados\registro.txt`.

## Mapa do projeto

| Local | Conteúdo |
| --- | --- |
| `src/` | Interface do Hexa4 (C#) |
| `motor/` | Mupen64Plus e plugins |
| `assets/` | Ícone |
| `compilar.bat` | Gera o `Hexa4.exe` |
| `.github/workflows/` | Compilação automática |

## Ajude a melhorar

Achou um problema? Abra uma [issue](../../issues) contando o que aconteceu e anexe o trecho relevante de `dados\registro.txt`. Não envie ROMs nem links para jogos.

## Créditos e licenças

A emulação é feita pelo [Mupen64Plus](https://github.com/mupen64plus), distribuído sob a GPL. O vídeo padrão é o [GLideN64](https://github.com/gonetz/GLideN64), também sob a GPL. As licenças dos componentes estão em [`motor/doc`](motor/doc).

O Hexa4 é um projeto independente, sem vínculo, patrocínio ou aprovação da Nintendo. "Nintendo" e "Nintendo 64" são marcas de seus respectivos donos.
