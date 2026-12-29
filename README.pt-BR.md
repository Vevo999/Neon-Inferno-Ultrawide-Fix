<p align="center"><img src="docs/banner-21x9.jpg" alt="Mod ultrawide para Neon Inferno"></p>

<h1 align="center">Neon Inferno Ultrawide</h1>

<p align="center"><a href="README.md">English</a> · <b>Português (Brasil)</b></p>

<p align="center">
  <a href="https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/releases/latest/download/NeonInferno-Ultrawide.zip"><b>⬇ BAIXAR O MOD (.zip)</b></a>
</p>

Suporte ultrawide de verdade para [Neon Inferno](https://store.steampowered.com/app/2957720/Neon_Inferno/) no PC. O jogo mostra mais cenário nas laterais, sem esticar, sem cortar e sem barras pretas.

![Em cima, o original em 16:9; embaixo, 21:9 com o mod](docs/before-after.png)

*Em cima: a imagem original em 16:9. Embaixo: a mesma cena em 21:9 com o mod.*

## O que faz

- Preenche telas 21:9 e 32:9 nas fases, nos menus, no mapa das fases e nas cenas.
- Tira as paredes invisíveis da antiga borda 16:9. O personagem, a moto e a mira vão até a borda real da tela.
- Os inimigos entram de fora da tela larga e usam a largura toda.
- Vida e pontuação ficam nos cantos da tela.
- Reconhece a sua tela sozinho. Em telas 16:9, 16:10 e 4:3 o jogo continua como era.

## Instalar

1. Feche o jogo.
2. **[Baixe o zip](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/releases/latest/download/NeonInferno-Ultrawide.zip)**.
3. No Steam, clique com o botão direito em **Neon Inferno** > **Gerenciar** > **Explorar arquivos locais**. Isso abre a pasta do jogo, onde quer que ela esteja.
4. Extraia **tudo** o que está no zip para essa pasta. Nenhum arquivo do jogo é substituído.
5. Abra o jogo pelo Steam. A primeira abertura demora um pouco mais.

A pasta deve ficar assim:

```
NEON INFERNO.exe
winhttp.dll
doorstop_config.ini
BepInEx\plugins\NeonInfernoUltrawide.dll
```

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
| 16:9, 16:10, 4:3 | Igual ao jogo original |

## Ajustes (opcional)

**F10** liga e desliga o ultrawide durante o jogo.

Depois da primeira abertura, você pode editar `BepInEx\config\community.neoninferno.ultrawide.cfg`:

| Ajuste | O que faz |
| --- | --- |
| `AspectRatio = auto` | Usa a proporção da sua tela |
| `AspectRatio = 21:9` | Força uma proporção. Num monitor 16:9, dá uma imagem larga com faixas em cima e embaixo |
| `HudAtScreenEdges = false` | Deixa a vida e a pontuação na área central |
| `ToggleKey = F10` | Troca a tecla de ligar e desligar |

## Problemas?

- **Nada mudou:** veja se o arquivo `BepInEx\LogOutput.log` existe. Se não existir, os arquivos foram para a pasta errada.
- **O jogo foi atualizado e algo ficou estranho:** o mod pula as partes do jogo que não reconhece mais. Desligue com F10 e avise.
- **Qualquer outra coisa:** [abra uma issue](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/issues), anexe o `BepInEx\LogOutput.log` e diga em qual fase aconteceu. O arquivo pode mostrar seu nome de usuário do Windows se o jogo estiver na sua pasta pessoal, então confira antes de postar.

Limites conhecidos: dois lugares continuam sendo buraco, como no jogo original (o vão entre as plataformas do elevador na fase 6 e a água ao lado das caixas na sala alagada da fase 5).

## Desinstalar

Apague `winhttp.dll`. Só isso já desliga o mod. Para remover tudo, apague também a pasta `BepInEx`, `doorstop_config.ini` e `.doorstop_version`.

## Compilar

Você precisa do .NET 8 SDK e do jogo com o mod (ou o BepInEx 5) instalado:

```
cd src
dotnet build -c Release -p:GameDir="C:\Caminho\Para\Neon Inferno"
```

O resultado é `src/out/NeonInfernoUltrawide.dll`.

## Créditos

Este é um mod não oficial, feito por fã. Não é feito nem apoiado pela Zenovia Interactive ou pela Retroware, e você precisa ter o jogo. Neon Inferno, seu logo, personagens e artes pertencem aos seus donos. As laterais em `src/art` foram geradas por IA para continuar os desenhos do próprio jogo, e a capa usa a arte oficial.

O mod usa o [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.4 e o [Unity Doorstop](https://github.com/NeighTools/UnityDoorstop), que já vêm no zip com as licenças (`BepInEx\licenses`).
