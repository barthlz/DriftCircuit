# DriftCircuit

**Responsáveis:** Luiz Gustavo Silva Bartholo, Felipe de Souza Santos e Vitor Kazuma.

## Conceito e objetivo

Jogo 3D de drift para um jogador no PC. O piloto escolhe um coupé e tenta sustentar derrapagens dentro de circuitos fechados. Cada fase começa com contagem regressiva e oferece 120 segundos para atingir sua própria meta. A velocidade e o ângulo de deslizamento determinam os pontos por segundo. O combo cresce com o tempo em drift e chega a ×4. Interromper o drift ou bater quebra a sequência. Os pontos já obtidos ficam no placar da fase.

## Controles e ciclo

W acelera, S freia e engata ré, A/D esterça, Espaço aciona o freio de mão e R volta à largada. Segure ←, → ou ↓ para observar o carro pela esquerda, direita ou frente. A última seta pressionada tem prioridade entre as que continuam seguradas. Ao soltar todas, a câmera volta à perseguição. ↑ fica sem função na corrida. Selecione Jogar, escolha o carro, espere GO, acelere antes da curva, inicie o drift e module a direção. Use o HUD para decidir quanto prolongar a manobra. O BMW E36 é mais ágil; o Skyline R34 tem maior aceleração e aderência lateral durante o drift. Esses ajustes estão nos prefabs.

| Fase | Meta | Situações de desafio |
|---|---:|---|
| Doca Norte | 10.000 | Slalom de cones com deslocamento de 2 m para cada lado da linha central. Na curva, três barreiras estreitam o lado direito. |
| Serra Vermelha | 30.000 | Slalom de 3 m para cada lado. A faixa de barreiras ocupa o lado esquerdo. Os barris soltos podem mudar de posição depois do contato. |
| Aeródromo 09 | 50.000 | Slalom de 4 m para cada lado. Uma sequência de barris exige escolher a trajetória de saída; as barreiras ocupam o lado direito. |

Em cada pista há dois portões automáticos. A zona de aproximação se estende 30 m para cada sentido. A cancela leva 0,45 s para subir; o jogador pode ver a abertura antes de cruzar. A travessa acompanha a animação com seu colisor. A abertura não atribui pontos. O risco de combo vem dos obstáculos e das curvas.

## Resultados

Nas duas primeiras fases a meta abre um aviso. O jogador pode avançar imediatamente ou continuar pontuando até o fim do tempo. Na terceira, atingir 12.000 abre Victory diretamente. Esgotar o tempo abaixo da meta abre Defeat. Em ambas as telas, escolher carro e recomeçar inicia a primeira pista com uma nova rodada e novos objetos de cena.

## Histórico de decisões

- **30/11/2026.** A base local reuniu três cenas de pista, corrida cronometrada, drift por Rigidbody, combo, dois carros e telas de resultado.
- **01/12/2026.** A revisão acadêmica substituiu o portão acionado pelo GO por dois portões de proximidade por pista. Acrescentou slalom, barreiras e barris empurráveis, instruções de controle e animação de avisos. A transição final e a derrota por tempo foram alinhadas às regras do campeonato.

## Base, referências e execução

A base técnica desta revisão é o próprio repositório DriftCircuit, revisão `e8e7133`. O documento de design indicado pela equipe é o [GDD DriftCircuit no Notion](https://app.notion.com/p/GDD-DriftCircuit-42837648a87e819cac19f4622561232f?source=copy_link). A identificação de um tutorial externo específico não consta do repositório.

Consulte [créditos](CREDITS.md), [roteiro de execução e demonstração](README.md) e [evidências dos critérios](CHECKLIST_REQUISITOS.md).
