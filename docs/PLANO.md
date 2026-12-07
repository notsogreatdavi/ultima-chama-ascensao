# Plano: Última Chama: Ascensão

Shoot 'em up vertical para a 3VA de Jogos Digitais (Atividade Complementar: mini-game shoot 'em up inspirado no 1942). Plano fechado em 2026-12-05. Este arquivo é a checklist viva: marcar `[x]` ao concluir cada item.

## Contexto

- Entrega: apresentação presencial ao professor, repositório GitHub com o projeto Unity e jogo WebGL público.
- Base: [Última Chama](https://github.com/notsogreatdavi/ultima-chama) ([jogar](https://notsogreatdavi.github.io/ultima-chama/)), survival top-down em arena feito para o DIU3 (nota 400/400). Este projeto começou como cópia dos arquivos versionados do commit `7d29d3d` daquele repositório, com histórico novo.
- Prazo: mais de 7 dias a partir de 2026-12-05. Escopo completo, com chefe e sons.

## Experiência

> Quero que o jogador sinta a tensão de subir rumo à luz enquanto a escuridão desce sobre ele, decidindo quando gastar a própria chama para sobreviver.

Pavio, a última chaminha acesa, sobe pela chaminé do Castelo Apagado para reacender o farol no topo. A câmera sobe sozinha. Os Breus descem em formações, e alguns atiram. A luz ao redor de Pavio é a vida dele.

## Decisões fechadas

| Tema | Decisão |
|---|---|
| Gênero | Shmup vertical com rolagem automática, estilo 1942 |
| Tela | 240x320 em retrato, 16 px por unidade (15x20 tiles). No WebGL, escala 3x = canvas 720x960 |
| Fase | Única e com fim: farol a cerca de 1.000 m, chefe no topo, vitória acende o farol |
| Vida | 5 chamas. Golpe: Pavio apaga (morre), reacende na base da tela com invulnerabilidade e perde 1 chama. 0 chamas = game over |
| Ação especial | Labareda = bomba: limpa inimigos e projéteis da tela, custa 1 chama (não pode usar com 1 chama) |
| Repositório | `ultima-chama-ascensao`, histórico novo, GitHub Pages pela branch `gh-pages` |

## Controles (alvo)

| Tecla | Ação |
|---|---|
| WASD / setas | Mover |
| Espaço / mouse esquerdo (segurar) | Faísca, tiro para cima |
| Shift / mouse direito | Sopro, dash com invulnerabilidade |
| Q / E | Labareda |
| ESC / P | Pausar |
| Enter | Jogar / reiniciar |

## Mapa da rubrica (1000 pontos)

| Pontos | Critério | Implementação planejada |
|---|---|---|
| 150 | Animações do personagem e do inimigo | Pavio: parado, correr, tiro, Sopro, dano, apagar e expressões. Breus: flutuar, dano, dissolver. Atirador: atirar. Chefe |
| 100 | Morte e reinício do personagem | Apagar e reacender na base. 0 chamas leva ao game over e ao reinício (`Bootstrap.Rebuild`) |
| 100 | Morte e respawn do inimigo | Faísca e Labareda dissolvem os Breus. `FormationSpawner` reaproveita instâncias (`ObjectPool`) em novas formações |
| 100 | Brinquedo vira jogo | Altitude como progresso, recorde, dificuldade por altitude |
| 50 | Menu de entrada, pausa e game over | `GameManager` + `UiKit`: menu, pausa, game over e vitória |
| 50 | Câmera especial OU IA do inimigo | Os dois. `ScrollCamera` (rolagem automática e tremor). IA: Caçadora prevê a posição e mergulha, Atirador mira com previsão, desvio de paredes |
| 150 | Ação especial com vantagem e punição | Labareda: limpa a tela, custa 1 chama e a luz encolhe |
| 100 | Sistema de recompensas | Lumen (pontos que somem), Calor (multiplicador que zera ao apanhar ou quando um Breu escapa por baixo), Vela (+1 chama), Brasa (tiro triplo temporário), bônus por formação inteira, recorde de pontos e de altitude |
| 200 | Criatividade da experiência | Escuridão, olhos brilhando descendo, luz que encolhe com a vida, farol como objetivo, chefe, sons |

Regras extras do enunciado: personagem com 3 ou mais ações (mover, Faísca, Sopro, Labareda); inimigos aparecem aos poucos e a dificuldade cresce; uma fase; Tilemap no cenário.

## Fases

### Fase 1: base e protótipo jogável (cerca de 2,5 h)

- [x] Pasta `14.08_ultima-chama-ascensao` com os arquivos versionados da base e `git init`
- [x] `productName` = "Ultima Chama Ascensao" (`ProjectSettings.asset` e `BuildScript.cs`)
- [x] `.gitignore` ampliado
- [x] Commit inicial: `chore(project): import base from ultima-chama`
- [x] Abrir no Unity 6000.6.3f1 e compilar sem erros (batchmode: 0 erros; 2 avisos CS0162 esperados por `UseLights = false`)
- [x] Resolução: `Bootstrap.SetupPixelPerfect` em 240x320; `defaultScreenWidthWeb`/`defaultScreenHeightWeb` = 720x960 em `ProjectSettings.asset`
- [x] Chave nova de recorde (`GameManager.BestKey` = `UltimaChamaAscensao.Best`)
- [x] `ScrollCamera` substitui `CameraFollow`: velocidade cresce com a altitude, mantém o tremor, não segue o player
- [x] Player: soma a velocidade do scroll no `FixedUpdate` e só depois prende aos limites da câmera; Faísca sempre para cima (tirar a mira do mouse); Sopro na direção do movimento
- [x] 1 inimigo descendo e `EnemyProjectile`; inimigos e projéteis que saem por baixo da tela somem
- [x] Testar a escuridão (`Darkness.cs`) com inimigos vindo do topo: raio maior para cima ou aviso na borda superior

Critério: dá para jogar 1 minuto subindo, atirando e levando tiro. Cumprido em 2026-12-05 (teste em play mode: 60 s, 4 ondas, 0 erros do jogo; aprovado jogando no Editor).

Notas da fase 1 (valem para as próximas):

- A rolagem anda no `FixedUpdate` (`ScrollCamera`, `DefaultExecutionOrder(-100)`) e o `LateUpdate` só interpola, como o `Rigidbody2D` com `Interpolate`. Breus e projéteis também interpolam. 1 unidade = 2 m; velocidade de 1,5 a 2,5 u/s até 1.000 m.
- Breu e Pavio não colidem fisicamente (`Physics2D.IgnoreCollision`): o contato dá dano por distância no `Enemy.Update`. Pavio tem colisor sem atrito para não frear ao encostar na parede.
- `YSort` saiu: ordens fixas (Breu 1000, Pavio 1100, itens acima da escuridão). Com o y absoluto da subida, a ordem cairia abaixo da escuridão.
- Luz em forma de ovo: alcança cerca de 7 unidades para cima e 4,2 para os lados. O aviso `itens/surgimento` aparece na borda superior antes de cada Breu.
- Provisórios que a fase 2 substitui: `ArenaBuilder` virou um poço reto de 15x300; `WaveSpawner` nasce Breus acima da tela; o Atirador (`ShooterEnemy`) usa a arte do Breu comum com outra cor.
- Parede se reconhece por `Collider2D.IsWall()` (`Physics2DExt`), que já funciona com o `CompositeCollider2D` da fase 2.
- Para a fase 2: com `ObjectPool` e Pavio reacendendo, trocar o `IgnoreCollision` por par por camadas próprias e `Physics2D.IgnoreLayerCollision` uma vez no `Bootstrap`. Ao reaproveitar um Breu, zerar `dead`, `knockback`, `hp` e o estado do Atirador (`stage`, `shots`) e religar `rb.simulated` e o colisor.

### Fase 2: cenário e inimigos (cerca de 3 h)

- [x] `TowerBuilder` substitui `ArenaBuilder`: um Tilemap só, com `TilemapCollider2D` usado por `CompositeCollider2D`. Linhas geradas à frente da câmera e apagadas atrás com `SetTile(null)`. Nunca destruir e recriar colliders
- [x] Paredes laterais de 2 tiles; estreitamentos deixam no mínimo 6 tiles livres (Pavio tem 2 de largura)
- [x] Breu comum: desce em senoide, em formação
- [x] Caçadora: para, prevê a posição de Pavio e mergulha
- [x] Atirador (novo): para perto do topo e atira mirando com previsão
- [x] Brutamontes: tanque lento
- [x] `FormationSpawner` substitui `WaveSpawner`: `ObjectPool`, dificuldade por altitude (velocidade do scroll, tamanho da formação, cadência de tiro, mistura de tipos)

Critério: aos 600 m o jogo está claramente mais difícil que aos 100 m. Cumprido em 2026-12-07 (validado no Editor com o MCP do Unity: console sem nenhuma entrada de erro na sessão inteira de jogo; aprovado pelo Davi).

Notas da fase 2:

- Camadas `Pavio` (6) e `Breu` (7) no `TagManager.asset`; `Physics2D.IgnoreLayerCollision` uma vez no `Bootstrap.Build`; o `IgnoreCollision` por par saiu do `Enemy.Create`. Faísca e projétil inimigo ficam em Default, então continuam colidindo com ambos.
- Pool: fila por tipo exato no `FormationSpawner` (morre com o Root no Rebuild, sem estática suja). `Enemy.Revive` teleporta com `interpolation = None` -> `rb.position` -> `Interpolate` para não deixar rastro; `Die` devolve após a dissolução (coroutine com tempo escalado, respeita HitStop); `Escape` devolve direto e o `OnDisable` tira de `All`. O contrato de reset das subclasses é o `ResetState()` virtual (estágios, timers, `playerRb`, cor do Atirador).
- `TowerBuilder`: geração e apagamento por linha inteira no `Update` (10 linhas à frente, 6 atrás), uma linha por vez enquanto a câmera anda, então o custo do collider é amortizado. Bandas de 24 linhas com semente fixa: layout igual entre as partidas, estreitamentos simétricos de 3 ou 4 tiles por lado (sempre 7 livres) mais frequentes e profundos com a altitude; banda 0 limpa para o respawn. `CorridorAt(y, raio)` devolve os limites livres para as formações se comprimirem em vez de esbarrar.
- Breu comum: senoide na `Velocity` (alvo x = centro + offset da formação + sway, clampado ao corredor; vx = erro do alvo * 5 + derivada da senoide * 0,5). `Time.time` é o relógio: congela na pausa e no HitStop junto com o resto.
- Caçadora: estágios Enter (desce até 4,2 u acima de Pavio, sem passar do topo), Aim (paira subindo com a câmera, windup de 0,75 s), Dive (8 u/s na direção prevista, previsão 0,6; depois sai por baixo e o pool recolhe).
- Dificuldade t = altitude/600: formação 4 -> 8 Breus, intervalo 3,8 -> 1,8 s, queda 1,8 -> 3,0 u/s, sway 0,9 -> 1,5. Mistura com gates: Caçadora >60 m (chance 0,20 -> 0,55), Atirador >100 m (fireInterval 1,4 -> 0,8 s), Brutamontes >200 m (hp 4). Valores elevados após playtest no mesmo dia (commit de ajuste à parte).
- Game view do Editor precisa do aspect customizado 240x320 (reiniciar o Editor volta para Free Aspect e o menu/câmera parecem quebrados; a build WebGL é fixa 720x960 e não sofre).

### Fase 3: morte, recompensas e primeiro WebGL (cerca de 2 h)

- [x] Golpe: animação de apagar, limpar projéteis inimigos, reacender na base com invulnerabilidade piscando
- [x] Labareda como bomba de tela inteira
- [x] Brasa; Breu que escapa zera o Calor; bônus por formação inteira
- [x] HUD com altitude e chamas; recorde de altitude
- [x] Fim da fase no farol, com tela de vitória
- [x] Criar o repositório no GitHub, build WebGL, publicar na `gh-pages`
- [ ] Testar tremido (jitter) da câmera na build WebGL, não no editor

Critério: link público jogável. Cumprido em 2026-12-07: repo `github.com/notsogreatdavi/ultima-chama-ascensao` (branch `main` com o projeto, branch `gh-pages` com a build) e jogo em `notsogreatdavi.github.io/ultima-chama-ascensao`.

Notas da fase 3:

- Morte no modelo do 1942: `Down` separado de `Alive`. O golpe desliga o colisor, toca `pavio/death`, limpa os projéteis (`EnemyProjectile.ClearAll`) e reacende 1 s depois na base da tela (`cam.Bottom + 0.8`, x clampado ao `CorridorAt`). Teleporte sem rastro (interpolação `None` -> posição -> `Interpolate`, como o `Enemy.Revive`). Invulnerabilidade piscando de 2,5 s. A escuridão quase engole o corpo apagado (ratio 0,12). 0 chamas segue para o game over sem reacender.
- `Enemy.Update` só causa dano com `!player.Down`; projétil nem toca (colisor desligado). Caçadora e Atirador continuam mirando o corpo, mas sem efeito.
- Labareda: mata tudo em vista (`cam.InView` margem 0) + limpa projéteis; anel escalado 4x centrado na câmera (o sprite cobre ~2,9 u de raio, 4x varre a diagonal da tela).
- Escape zera o Calor: `ResetCombo()` compartilhado entre `OnPlayerHit` e `OnEnemyEscaped` (banner "CALOR PERDIDO" quando o combo era 5+). Breu da mistura conta igual: deixar qualquer um passar punir.
- Bônus por formação inteira: `FormationGroup` aninhada no `FormationSpawner`, só com os slots da formação principal (mistura fica fora). `Die`/`Escape` chamam `OnDeath`/`OnEscape`; `Revive` limpa o grupo. Bônus de `25 x multiplicador` no último morto (multiplicador de antes do kill final) + 30% de chance de Brasa cair ali.
- Brasa (`itens/brasa`, 4 quadros gerados em `tools/sprites/itens.py`): 8 s de tiro triplo (Faíscas a ±12°). Drop: 30% ao completar formação; senão 4% no `Die` (Vela 7% antes).
- HUD: altitude no topo centro (entre as chamas e os pontos), painel de pontos estreitado para `w-88`; recorde de altitude em `UltimaChamaAscensao.BestAlt` mostrado no HUD, no menu e no game over (caixa ALTITUDE no lugar de FORMAÇÃO).
- Vitória: desaceleração linear nos últimos 40 m (piso de 30% da velocidade) com corte duro em 1000 m no `ScrollCamera.FixedUpdate`; câmera para em 1000 m exatos; `FormationSpawner` para de criar em 940 m; farol 16x48 (`tiles.py`, `FarolBaseY` 516, `GlowOrder`, nasce quando `cam.Top > 514`). `Victory()`: salva os recordes, afugenta os Breus restantes (`Despawn`, sem recompensa) e limpa projéteis; tela "O FAROL REACENDEU" com pontos/altitude/recorde; Enter volta ao menu.
- Rampa de vitória, lição da revisão: a primeira versão proporcional à distância restante (`1 - (alt-940)/60`) nunca alcançava 1000 m, porque o passo por frame caía abaixo da precisão float32 perto do alvo (estagnava em 999,98 m). Corrigida com piso de velocidade + corte duro; validada por simulação float32 e por play mode em batchmode (vitória em 18,1 s saindo de 940 m, altitude 1000,00 exata, sem erros).
- Validação em play mode via MCP (2026-12-07): console sem nenhuma entrada de erro na sessão. Testado de verdade: golpe e respawn na base, escape zerando o Calor (3 -> 0), Labareda limpando a tela, bônus de formação com aritmética fechada (45 = 20 dos kills + 25 do bônus, banner "FORMAÇÃO COMPLETA"), Brasa coletada com trio ativo, vitória em 1000 m (farol criado, câmera parada, Breus afugentados) e game over seguido de `Rebuild`.

### Fase 4: arte (cerca de 2 h)

- [ ] `tools/sprites`: tiles da torre (parede, fundo, estreitamento)
- [ ] Atirador: flutuar, atirar, dano, dissolver e olhos
- [ ] Projétil inimigo com arte própria (hoje é a Faísca roxa); Brasa e farol têm arte básica da fase 3, refinar
- [ ] Pavio voando, se as animações atuais não servirem
- [ ] Regerar com `python3 tools/sprites/build_sprites.py --unity Assets/Resources/Sprites`

### Fase 5: extras e entrega (cerca de 4 h)

- [ ] Chefe Guardião do Farol: padrões de tiro e barra de vida
- [ ] Sons: WAV gerados por script Python em `tools/`, carregados de `Resources`; áudio liberado no clique de "Jogar"
- [ ] Balanceamento: de 3 a 5 minutos até o farol
- [ ] README com mapa da rubrica, controles e link do jogo
- [ ] Roteiro da apresentação presencial

## Ordem de corte se o tempo apertar

1. Sons: só 3 efeitos, sem música.
2. Chefe vira um Brutamontes gigante.
3. Brasa (o Lumen já cobre a recompensa).
4. Estreitamentos: paredes retas.

Nunca cortar: tiro inimigo, Labareda com custo e respawn do player.

## Riscos técnicos

- Escuridão: o inimigo nasce no escuro. Testar na fase 1.
- Jitter: `PixelPerfectCamera` com câmera em movimento contínuo. Validar na build WebGL, gravando 30 s.
- Física: câmera em `LateUpdate`; player em `FixedUpdate`, com a velocidade do scroll somada antes de prender aos limites.
- `GameManager.HitStop` usa `timeScale` 0.05. O scroll e os padrões de tiro devem usar o tempo escalado para respeitar o hitstop e a pausa.
- Áudio no WebGL fica bloqueado até a primeira interação do usuário.
- A invulnerabilidade do Sopro numa tela estreita pode virar exploit. Conferir no balanceamento.
- A luz 2D do URP falha no WebGL: manter `Bootstrap.UseLights = false` (escuridão por `Darkness.cs`).

## Verificação

- Console do Unity sem erros.
- Roteiro de teste: menu → jogar → subir → destruir formação → Lumen e Calor → apanhar (apaga, reacende, Calor zera) → Labareda (limpa a tela, -1 chama) → pausa → game over → reiniciar. Depois: chegar ao farol → vitória.
- Build WebGL abre pelo link do GitHub Pages.

## Commits previstos (Conventional Commits)

- `chore(project): import base from ultima-chama`
- `feat(camera): add vertical auto scroll camera`
- `feat(player): clamp to screen and shoot upwards`
- `feat(enemy): add enemy projectiles and shooter breu`
- `feat(arena): build scrolling tower tilemap`
- `feat(spawn): add formation spawner with object pool`
- `feat(rewards): add brasa power up and altitude record`
- `feat(boss): add lighthouse guardian`
- `feat(audio): add generated sound effects`
- `docs(readme): add rubric map and play link`
