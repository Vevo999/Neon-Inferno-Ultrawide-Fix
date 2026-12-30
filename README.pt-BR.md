<p align="center"><img src="docs/banner-21x9.jpg" alt="Mod ultrawide para Neon Inferno"></p>

<h1 align="center">Neon Inferno Ultrawide + FPS desbloqueado</h1>

<p align="center"><a href="README.md">English</a> · <b>Português (Brasil)</b></p>

<p align="center">
  <a href="https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/raw/main/download/NeonInferno-Ultrawide.zip"><b>⬇ BAIXAR O MOD (.zip)</b></a><br>Versão 1.5.1
</p>

Suporte ultrawide de verdade e FPS desbloqueado para [Neon Inferno](https://store.steampowered.com/app/2957720/Neon_Inferno/) no PC. O jogo mostra mais cenário nas laterais, sem esticar, sem cortar e sem barras pretas, e o movimento acompanha os Hz do monitor.

![Em cima, o original em 16:9; embaixo, 21:9 com o mod](docs/before-after.png)

*Em cima: a imagem original em 16:9. Embaixo: a mesma cena em 21:9 com o mod.*

## O que faz

**Ultrawide**

- Preenche telas 21:9 e 32:9 nas fases, nos menus, no mapa das fases e nas cenas.
- Tira as paredes invisíveis da antiga borda 16:9. O personagem, a moto e a mira vão até a borda real da tela.
- Os inimigos entram de fora da tela larga e usam a largura toda.
- Vida e pontuação ficam nos cantos da tela.
- Reconhece a sua tela sozinho. Em telas 16:9, 16:10 e 4:3 a imagem mantém o tamanho original.

**FPS desbloqueado** (funciona em qualquer tela, inclusive 16:9)

- Um quadro por atualização da tela: 120, 144, 165, 240 Hz e assim por diante.
- Motos, drones, plataformas e cenário que só se moviam 60 vezes por segundo agora se movem em todos os quadros.
- O jogo roda na velocidade original. As regras e a física continuam calculadas 60 vezes por segundo, porque o jogo conta esses passos. O mod desenha as posições intermediárias, então o que ele suaviza aparece até 1/60 de segundo depois.
- Corrige efeitos e uma cena da fase 6 que aceleravam acima de 60 FPS no jogo original.

## Instalar

1. Feche o jogo.
2. **[Baixe o zip](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/raw/main/download/NeonInferno-Ultrawide.zip)**.
3. No Steam, clique com o botão direito em **Neon Inferno** > **Gerenciar** > **Explorar arquivos locais**. Isso abre a pasta do jogo, onde quer que ela esteja.
4. Extraia **tudo** o que está no zip para essa pasta. Nenhum arquivo do jogo é substituído.
5. Abra o jogo pelo Steam. A primeira abertura demora um pouco mais.

A pasta deve ficar assim:

```
NEON INFERNO.exe
winhttp.dll
doorstop_config.ini
BepInEx\plugins\NeonInfernoUltrawide.dll
BepInEx\plugins\NeonInfernoHighFPS.dll
```

Os dois mods são independentes. Se quiser só um, apague o `.dll` do outro em `BepInEx\plugins`.

Já usa o mod ultrawide? Extraia o zip novo por cima. Seus ajustes são mantidos.

Em tela cheia o jogo usa a resolução da área de trabalho do Windows, então deixe o Windows na resolução do seu monitor (por exemplo, 3440x1440).

### Steam Deck e Linux (Proton)

Siga os mesmos passos e coloque isto no Steam, em **Propriedades** > **Opções de inicialização**:

```
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

## Telas

| Tela | Resultado |
| --- | --- |
| 21:9 (2560x1080, 3440x1440, 3840x1600) | Tela toda |
| 32:9 (3840x1080, 5120x1440) | Tela toda |
| Três monitores, 48:9 (5760x1080) | A maioria das fases ocupa a tela toda. Menus, cenas e algumas salas têm laterais desfocadas |
| 16:9, 16:10, 4:3 | Imagem no tamanho original, com o FPS desbloqueado |

## Ajustes (opcional)

**F10** liga e desliga o ultrawide durante o jogo. **F9** faz o mesmo com o movimento suave.

Depois da primeira abertura, você pode editar os arquivos em `BepInEx\config`.

Ultrawide, `BepInEx\config\community.neoninferno.ultrawide.cfg`:

| Ajuste | O que faz |
| --- | --- |
| `AspectRatio = auto` | Usa a proporção da sua tela |
| `AspectRatio = 21:9` | Força uma proporção. Num monitor 16:9, dá uma imagem larga com faixas em cima e embaixo |
| `HudAtScreenEdges = false` | Deixa a vida e a pontuação na área central |
| `ToggleKey = F10` | Troca a tecla de ligar e desligar |

FPS, `BepInEx\config\community.neoninferno.highfps.cfg`:

| Ajuste | O que faz |
| --- | --- |
| `FrameRate = monitor` | Um quadro por atualização da tela (V-Sync) |
| `FrameRate = game` | Segue a opção V-Sync do menu do jogo |
| `FrameRate = 144` | Limite fixo, sem V-Sync |
| `SmoothMotion = false` | Desliga o movimento suave |
| `ToggleKey = F9` | Troca a tecla de ligar e desligar |

## Problemas?

- **Nada mudou:** veja se o arquivo `BepInEx\LogOutput.log` existe. Se não existir, os arquivos foram para a pasta errada.
- **O jogo para num lugar e não continua:** use um mod de ultrawide só. Dois ao mesmo tempo brigam pela câmera. Apague o outro de `BepInEx\plugins` (o `NeonInfernoHighFPS.dll` pode ficar).
- **O jogo foi atualizado e algo ficou estranho:** o mod pula as partes do jogo que não reconhece mais. Desligue com F10 ou F9 e avise.
- **Qualquer outra coisa:** [abra uma issue](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/issues), anexe o `BepInEx\LogOutput.log` e diga em qual fase aconteceu. O arquivo pode mostrar seu nome de usuário do Windows se o jogo estiver na sua pasta pessoal, então confira antes de postar.

Limites conhecidos: dois lugares continuam sendo buraco, como no jogo original (o vão entre as plataformas do elevador na fase 6 e a água ao lado das caixas na sala alagada da fase 5).

## Desinstalar

Apague `winhttp.dll`. Só isso já desliga os dois mods. Para remover tudo, apague também a pasta `BepInEx`, `doorstop_config.ini` e `.doorstop_version`.

## Compilar

Você precisa do .NET 8 SDK e do jogo com o mod (ou o BepInEx 5) instalado:

```
dotnet build src/Ultrawide -c Release -p:GameDir="C:\Caminho\Para\Neon Inferno"
dotnet build src/HighFPS -c Release -p:GameDir="C:\Caminho\Para\Neon Inferno"
```

Cada `.dll` é criado na pasta `out` do seu projeto.

## Versões

- **1.5.1:** ultrawide 1.4.1. Se houver outro mod de ultrawide instalado, ele é desligado e um aviso aparece na tela. No restaurante da fase 4, corrige inimigos que podiam ficar logo fora da tela e parar a fase. O FPS desbloqueado continua na 1.0.0.
- **1.5.0:** inclui o FPS desbloqueado 1.0.0. O ultrawide continua na 1.4.0.
- **1.4.0:** primeira versão pública, só com o ultrawide.

## Créditos

Este é um mod não oficial, feito por fã. Não é feito nem apoiado pela Zenovia Interactive ou pela Retroware, e você precisa ter o jogo. Neon Inferno, seu logo, personagens e artes pertencem aos seus donos. As laterais em `src/Ultrawide/art` foram geradas por IA para continuar os desenhos do próprio jogo, e a capa usa a arte oficial.

O mod usa o [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.4 e o [Unity Doorstop](https://github.com/NeighTools/UnityDoorstop), que já vêm no zip com as licenças (`BepInEx\licenses`).
