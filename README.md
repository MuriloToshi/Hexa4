<p align="center"><img src="assets/icone.png" width="160" alt="Ícone do Hexa4"></p>

<h1 align="center">Hexa4</h1>

<p align="center">Emulador de Nintendo 64 para Windows, simples e em português.</p>

> [!IMPORTANT]
> **O Hexa4 é apenas um emulador. Ele não fornece, não inclui e não indica onde baixar ROMs ou jogos.**
> Use somente cópias que você tem o direito de usar. Pedidos de ROMs não serão atendidos.

O Hexa4 é uma interface para o motor [Mupen64Plus](https://mupen64plus.org/): você escolhe o jogo na sua biblioteca e joga, sem mexer em arquivos de configuração.

## Recursos

- **Biblioteca de jogos** com busca, favoritos, região, tempo jogado e data da última partida
- Abre `.z64`, `.n64`, `.v64` e `.zip`, inclusive arrastando para a janela
- **Controles para até 4 jogadores**, no teclado ou no controle, com Memory Pak e Rumble Pak
- **Opções gráficas:** resolução, tela cheia, 4:3 ou 16:9, suavização, V-Sync e FPS
- Cópia de segurança dos saves antes de cada partida
- Visual claro inspirado no macOS, em azul, amarelo e vermelho

## Como usar

Requisitos: Windows 64 bits com .NET Framework 4.

1. Baixe o projeto em **Code > Download ZIP** e extraia tudo.
2. Execute `compilar.bat` uma vez para gerar o `Hexa4.exe`.
3. Abra o `Hexa4.exe`, clique em **Abrir**, escolha o jogo e clique em **Jogar**.

Se o Windows mostrar "O Windows protegeu o computador", é porque o programa não tem assinatura digital: **Mais informações > Executar assim mesmo**.

## Atalhos durante o jogo

| Tecla | Ação |
| --- | --- |
| `Esc` | Sair do jogo |
| `Alt` + `Enter` | Alternar tela cheia |
| `F5` | Salvar estado |
| `F7` | Carregar estado |

Os saves ficam em `dados\saves` e o registro de erros em `dados\registro.txt`.

## Créditos e licenças

A emulação é feita pelo [Mupen64Plus](https://github.com/mupen64plus) 2.6.0, distribuído sob a GPL. As licenças dos componentes estão em [`motor/doc`](motor/doc).

## Aviso legal

O Hexa4 é um projeto independente, sem vínculo, patrocínio ou aprovação da Nintendo. "Nintendo" e "Nintendo 64" são marcas de seus respectivos donos.
