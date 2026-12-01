# Evidências para avaliação

## Auditoria da revisão inicial

| Itens | O que já existia | Lacuna encontrada |
|---|---|---|
| 1, 7, 8 e 9 | Controle em C#, sete cenas habilitadas, seleção, HUD, cronômetro e cálculo de metas | O menu precisava informar os controles. O tratamento dos resultados confundia o término da rodada com derrota e solicitava confirmação na última meta. |
| 2, 3 e 4 | Carros com Rigidbody, pista e guarda-corpos com colisão, carros e cancela de largada em prefabs | Faltavam obstáculos soltos, um portão de proximidade com passagem física e múltiplas instâncias vinculadas dos desafios. |
| 5 e 6 | Braço animado na largada, músicas nas pistas e efeitos de resultado | A cancela dependia do início da corrida. Faltavam o ciclo de abertura e fechamento por aproximação, sinal repetível, música no menu e animação do aviso. |
| 10 e 11 | Câmera de perseguição, materiais de cenário, dois comportamentos de carro e combo de drift | Faltavam trechos de slalom e obstáculos físicos que permitissem demonstrar o custo de uma colisão. |
| 12 | Projeto-fonte com scripts, cenas e prefabs | Faltavam o mapeamento das evidências, os créditos consolidados e um roteiro de demonstração. |

## Evidências na entrega

| Item | Cena, objeto e implementação | Comportamento a demonstrar |
|---|---|---|
| 1. C# | MainMenu / DriftCircuit / DriftGame; Track1 / carro / DriftCar; DriftRound | Leia “Como jogar”. Após GO, acelere e faça drift. O placar sobe durante a manobra e para ao endireitar. A meta dispara uma vez. |
| 2. Colisões | Track1–3 / Asfalto, Guard-rail, Gate/Porta, Cone, Barreira; GateController | O carro repousa no piso. A barreira bloqueia o carro. O BoxCollider em modo trigger abre a cancela; a travessa tem outro BoxCollider sólido. |
| 3. Física | Track1–3 / Desafios / Cone e Barril / Rigidbody; carro / DriftCar | Bata lateralmente num cone e em um barril. Observe deslocamento, tombamento e perda de combo. |
| 4. Prefabs | Desafios nas três pistas; Prefabs/Gate, Cone, Barreira e Barril | Selecione as instâncias na Hierarchy e use Select Prefab. Cada pista contém 2 portões, 5 cones, 3 barreiras e 3 barris. |
| 5. Animação | Gate / Animator / GateAnimator e GateController; Animations/GateOpen e GateClose | Aproxime-se, pare sob a cancela e depois saia. Observe Closed → Opening → Open → Closing → Closed. A parte móvel sobe 4 m. |
| 6. Áudio | MainMenu e CarSelect / Música do menu; Track1–3 / BackgroundMusic; Gate / AudioSource; Victory e Defeat / ResultSound | Ouça a música em loop. Volte ao mesmo portão após fechar e ouça novo sinal. Cada resultado toca seu efeito uma vez. |
| 7. Cenas | ProjectSettings/EditorBuildSettings.asset; DriftGame.Load | Menu → seleção → três pistas → resultado → seleção. As sete cenas estão habilitadas. |
| 8. Canvas | MainMenu / Interface / botão Jogar; Track1–3 / Interface / DriftGame.ShowHud | Clique no menu e veja pontuação, meta, barra de progresso, tempo, velocidade e combo responderem à corrida. |
| 9. Reinício e resultados | DriftRound.Tick, DriftGame.StartRun, FinishNow, Load; Victory e Defeat | Teste tempo esgotado e vitória antecipada. Recomece após cada resultado. A rodada nasce com 0 pontos, ×1, 2:00, cones em pé e portões fechados fora da zona. |
| 10. Legibilidade | Track1–3 / câmera principal / DriftGame.LateUpdate; CarLighting e Materials | A câmera persegue o carro. Identifique zebra vermelha, pilares escuros, viga metálica, cones e barris. |
| 11. Risco e recompensa | DriftRound.Combo; DriftCar.CheckWallContact; Desafios e os dois prefabs de carro | Compare um drift longo com uma colisão. Teste slalom, curva estreitada e barris; experimente os dois carros. Veja variações por pista no GDD. |
| 12. Projeto-fonte | ProjectSettings/ProjectVersion.txt; Assets/DriftCircuit/{Scenes,Scripts,Editor,Animations,Prefabs,Audio} | Abra no Unity 6000.6.9f1, inspecione assets, execute MainMenu e acompanhe o Console. |

## Resultado da verificação de 01/12/2026

O Unity 6000.6.9f1 compilou os scripts e abriu as sete cenas em uma cópia de teste. A inspeção dos objetos de cena passou nas verificações de scripts ausentes e referências de materiais e shaders. Cada pista apresentou as 13 instâncias vinculadas previstas.

Em Play Mode, o teste passou pelo menu e pela seleção, posicionou o carro na zona do portão, confirmou a subida e a descida da porta e lançou o carro contra um cone, que se deslocou. Também verificou o avanço nas duas primeiras metas, a vitória automática na terceira, a derrota por tempo e o reinício pela seleção após ambos os resultados. Para testar as transições, o teste aproximou o placar das metas e encurtou o tempo restante.

A condução com o teclado virtual em modo sem janela não produziu aceleração mensurável. A demonstração com teclado físico, uma corrida completa fazendo os pontos e a escuta dos efeitos e músicas ainda precisam ser feitas na janela Game. O log também registrou uma exceção do indexador interno UnityEditor.Search ao entrar em Play Mode. O teste de fluxo terminou com PASS, mas a condição de Console inteiramente limpo permanece pendente.

