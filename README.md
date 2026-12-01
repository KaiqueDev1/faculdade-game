# Faísca: A Última Brasa

> Jogo de plataforma 2D feito na Unity 6.6 com C#, para a disciplina de Game Development.

![Menu do jogo](Docs/Prints/00_menu.png)

## Sobre o jogo

O Grande Fogo que aquecia o Vale se apagou, e o mundo está congelando. **Faísca**, a última brasa viva, precisa atravessar quatro regiões geladas recolhendo **Brasas** e os **Fragmentos da Chama** para reacender a Fornalha no topo da montanha.

O jogo foi pensado para ensinar uma habilidade nova em cada fase e cobrar todas juntas no final:

| Fase | Nome | O que o jogador aprende | Desafios |
|---|---|---|---|
| 1 | Floresta Cinzenta | Andar, correr e pular | Buracos pequenos, poucos inimigos patrulheiros |
| 2 | Cavernas de Gelo | Escalar cipós | Espinhos, subidas verticais, patrulheiros em plataformas estreitas |
| 3 | Ruínas Suspensas | Pulo preciso e tempo de reação | Plataformas móveis, inimigos voadores, buracos largos |
| 4 | Pico da Fornalha | Tudo combinado | Plataformas que caem, voadores + espinhos, saída que exige os 3 fragmentos |

## Mecânicas

- **Andar e correr:** aceleração e desaceleração suaves; segurar Shift aumenta a velocidade.
- **Pular:** pulo variável (soltar o botão cedo dá um pulo mais baixo), *coyote time* (dá para pular logo depois de sair da beirada) e *jump buffer* (apertar um pouco antes de tocar o chão também vale). A queda é mais rápida que a subida, para o pulo ficar firme.
- **Escalar:** nos cipós, sobe e desce com ↑/↓ e solta com um pulo.
- **Vidas:** começa com 3. Encostar em inimigo ou espinho tira 1 vida, empurra o personagem e deixa ele piscando e invencível por 1,5 s. Cair num buraco tira 1 vida e volta ao último checkpoint. Sem vidas, Game Over.
- **Coletáveis:**
  - **Brasa** (10 pontos). A cada 50 brasas, 1 vida extra.
  - **Fragmento da Chama** (500 pontos). Três escondidos em cada fase.
  - **Coração** (+1 vida).
- **Inimigos:** patrulheiros de chão (viram ao achar parede ou beirada) e voadores (seguem uma rota). Pular em cima derrota o inimigo e dá 100 pontos.
- **Checkpoints:** fogueiras que acendem ao passar e marcam o ponto de volta.
- **Feedback:** som ao coletar, "pulinho" nos números da HUD, câmera tremendo ao levar dano, personagem piscando enquanto está invencível.
- **HUD:** vidas, pontuação, brasas e fragmentos da fase (ex.: `2/3`).

## Controles

| Ação | Teclado | Controle (gamepad) |
|---|---|---|
| Andar | A / D ou ← / → | Analógico esquerdo ou direcional |
| Correr | Shift (segurar) | X / Quadrado ou gatilho direito (segurar) |
| Pular | Espaço | A (Xbox) / X (PlayStation) |
| Escalar | W / S ou ↑ / ↓ (encostado no cipó) | Analógico esquerdo |
| Pausar | Esc ou P | Start |

## Como executar

**Jogar a versão pronta (Windows):**
1. Baixe o `Faisca-Windows.zip` em [Releases](../../releases).
2. Extraia a pasta e abra `Faisca.exe`.

**Abrir o projeto na Unity:**
1. Instale a **Unity 6.6 (6000.6.10f1)** pelo Unity Hub.
2. Clone este repositório e, no Unity Hub, clique em **Add** e escolha a pasta.
3. Abra a cena `Assets/Scenes/MainMenu.unity` e aperte **Play**.

**Gerar o executável:** no menu da Unity, clique em **Faísca > Gerar executável (Windows)**. O jogo sai em `Build/Windows/Faisca.exe`.

**Ferramentas do editor (menu Faísca):**
- **Montar todas as cenas:** recria o menu, as 4 fases, o Game Over e a Vitória com a arte, as animações e os sons.
- **Tirar prints das fases:** salva prints em 1920x1080 em `Docs/Prints`.
- **Gerar executável (Windows):** faz o build do jogo.

## Prints

| | |
|---|---|
| ![Fase 1](Docs/Prints/fase1_1.png) | ![Fase 2](Docs/Prints/fase2_3.png) |
| **Fase 1: Floresta Cinzenta** | **Fase 2: Cavernas de Gelo** |
| ![Fase 3](Docs/Prints/fase3_2.png) | ![Fase 4](Docs/Prints/fase4_4.png) |
| **Fase 3: Ruínas Suspensas** | **Fase 4: Pico da Fornalha** |
| ![Game Over](Docs/Prints/05_game_over.png) | ![Vitória](Docs/Prints/06_vitoria.png) |
| **Game Over** | **Vitória** |

Todos os prints estão em [Docs/Prints](Docs/Prints).

## Estrutura do código

```
Assets/Scripts/
├── Core/          GameManager (vidas, pontos), LevelManager (fases), AudioManager, Bootstrapper, LevelMusic
├── Player/        PlayerController (movimento + Animator), PlayerHealth (dano, respawn)
├── Enemies/       Enemy (dano e pisão), EnemyPatrol (chão), EnemyFlyer (voador)
├── Collectibles/  Collectible (brasa, fragmento, coração)
├── Environment/   Climbable, Hazard, KillZone, Checkpoint, LevelExit, MovingPlatform, FallingPlatform
├── UI/            HUDController, PauseMenu, MenuController
└── Camera/        CameraFollow (segue, olha à frente, treme)
```

Os scripts conversam por **eventos**: o `GameManager` avisa quando vidas, pontos ou itens mudam, e a HUD só escuta. Assim nenhum script de jogo precisa conhecer a interface. As cenas são montadas automaticamente pelo script de editor `Assets/Editor/FaiscaSceneBuilder.cs` (menu **Faísca > Montar todas as cenas**).

## Créditos

- **Programação e design:** Kaique
- **Sprites (personagem, inimigos, itens, cenários e fundos):** arte em pixel art original, criada para este projeto por código (`tools/gerar_sprites.py`, Python + Pillow). Licença: CC0 (domínio público).
- **Músicas (menu e 4 fases, estilo chiptune):** compostas e sintetizadas para este projeto por código (`tools/gerar_audio.py`, Python + NumPy). Licença: CC0.
- **Efeitos sonoros (pulo, aterrissagem, coleta, dano, pisão, checkpoint, fase completa, game over, clique):** sintetizados por código em `tools/gerar_audio.py`. Licença: CC0.
- **Fonte:** LiberationSans, que vem com o TextMeshPro da Unity (licença SIL Open Font License).
- **Motor:** Unity 6 (URP 2D) com Input System e TextMeshPro.

Para recriar a arte ou os sons: `pip install pillow numpy` e rode `python tools/gerar_sprites.py` ou `python tools/gerar_audio.py` na pasta do projeto.
