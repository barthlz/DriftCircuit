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

- **02/12/2026.** Integração da revisão Blender do BMW E36 325i na cópia do commit de balanceamento `789aba2`. A pintura usa o atlas do modelo, com rodas independentes, vidros dianteiro e traseiro, laterais abertas, faixa FriendsFuel e neon inferior. Os parâmetros de condução continuam no componente DriftCar do prefab. A rodada desta cópia usa 60/100/120 segundos e 10.000/30.000/50.000 pontos.

### Referência técnica do BMW anterior

O prefab antigo usava Rigidbody de 1.390 kg, amortecimento linear 0, angular 0,05, centro de massa em (0; −0,16; 0) e trava de rotação X/Z. O BoxCollider media 1,79 × 0,957 × 4,498 m. DriftCar aplicava aceleração de 13,2 m/s², resposta de giro 1,82 e aderência lateral em drift 0,7, com redução progressiva da força até 42 m/s. CarVisuals criava quatro sensores por raycast de raio visual 0,325 m e os emissores de fumaça. Dois TrailRenderers e um AudioSource estavam na raiz ou em seus filhos. O prefab não continha WheelColliders nem uma tabela de torque ou molas. A câmera pertence à cena.

## Base, referências e execução

O prefab jogável `BMW_E36` mantém os scripts e o Rigidbody do carro original. Em `Visual/Model` fica a instância do FBX de 4,44 m, com 41.510 triângulos nesta revisão. Os quatro WheelColliders de raio 0,328 m ficam em suportes separados. A suspensão tem 0,10 m de curso, mola de 60.000 N/m e amortecimento de 4.400 N·s/m. O eixo traseiro recebe torque nas duas rodas. O controle calcula a força a partir do pedal e da velocidade, divide-a pelo eixo e usa o raio real dos pneus para convertê-la em torque. A aderência lateral baixa das rodas deixa o controle de drift cuidar do deslizamento. Os dois colisores de caixa cobrem a parte inferior e a cabine. O prefab anterior está em `Assets/_Backup`.

No teste de largada com W por 1,3 segundo, o BMW em blocos alcançou 13,39 m/s na Track1. O BMW do Blender chegou a 13,16 m/s na mesma pista, com os mesmos comandos. O teste confirmou também o acionamento de fumaça e marcas durante a derrapagem. O limite de força continua sendo calculado pela mesma curva até 42 m/s.

A base técnica da primeira revisão é o próprio repositório DriftCircuit, revisão `e8e7133`. O documento de design indicado pela equipe é o [GDD DriftCircuit no Notion](https://app.notion.com/p/GDD-DriftCircuit-42837648a87e819cac19f4622561232f?source=copy_link). A identificação de um tutorial externo específico não consta do repositório.

Consulte [créditos](CREDITS.md), [roteiro de execução e demonstração](README.md) e [evidências dos critérios](CHECKLIST_REQUISITOS.md).
