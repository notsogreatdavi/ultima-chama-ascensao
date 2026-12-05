# Última Chama: Ascensão

Shoot 'em up vertical em pixel art feito em Unity para a 3VA de Jogos Digitais. É uma adaptação do [Última Chama](https://github.com/notsogreatdavi/ultima-chama), survival top-down feito no DIU3.

**Status:** em desenvolvimento. O plano e a checklist estão em [`docs/PLANO.md`](docs/PLANO.md).

## Experiência

> Quero que o jogador sinta a tensão de subir rumo à luz enquanto a escuridão desce sobre ele, decidindo quando gastar a própria chama para sobreviver.

Pavio, a última chaminha acesa, sobe pela chaminé do Castelo Apagado para reacender o farol no topo. Os Breus descem para apagá-lo.

## Controles

| Tecla | Ação |
|---|---|
| WASD / setas | Mover |
| Espaço / mouse esquerdo | Faísca (tiro) |
| Shift / mouse direito | Sopro (dash, invulnerável durante) |
| Q / E | Labareda: limpa a tela, custa 1 chama |
| ESC / P | Pausar |
| Enter | Jogar / reiniciar |

## Estrutura

Todo o jogo é montado por código a partir de `Assets/Scripts/Bootstrap.cs` (`RuntimeInitializeOnLoadMethod`). A cena só precisa existir.

## Arte

Pixel art original. Todos os sprites saem de `tools/sprites/` (Python + Pillow). Para regenerar:

```
python3 tools/sprites/build_sprites.py --unity Assets/Resources/Sprites
```

O `Assets/Editor/PixelArtImporter.cs` configura os PNGs sozinho (filtro Point, 16 px por unidade). Se precisar, use o menu **Tools → Reimportar sprites**.

Fontes: [Silkscreen](https://fonts.google.com/specimen/Silkscreen) e [Pixelify Sans](https://fonts.google.com/specimen/Pixelify+Sans), licença SIL OFL (arquivos em `Assets/Resources/Fonts/`).

## Build WebGL

No editor, menu **Build → WebGL**, ou:

```
Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWebGL
```

Saída em `Builds/WebGL`.
