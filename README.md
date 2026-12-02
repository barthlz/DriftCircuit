# DriftCircuit

Jogo 3D de drift feito em Unity (C#), trabalho acadêmico da disciplina de jogos 3D. O jogador escolhe um carro, corre por três pistas e precisa bater a meta de pontos fazendo drift antes que o tempo acabe.

## Versões

- Unity 6.6 (`6000.6.9f1`)
- Universal Render Pipeline (URP)
- Input System

## Como abrir o projeto

1. Clone o repositório:
   ```
   git clone https://github.com/barthlz/DriftCircuit.git
   ```
2. No Unity Hub, clique em **Add > Add project from disk** e escolha a pasta clonada.
3. Abra o projeto com a versão `6000.6.9f1`.
4. Abra a cena `Assets/DriftCircuit/Scenes/MainMenu.unity` e aperte **Play**.

## Controles

| Tecla | Ação |
| --- | --- |
| W | Acelerar |
| S | Frear e engatar a ré |
| A / D | Esterçar |
| ← / → / ↓ (segurar) | Ver o carro pela esquerda, direita ou frente. Solte para voltar à perseguição. A última seta segurada tem prioridade. |
| ↑ | Sem função na corrida |
| Espaço | Freio de mão |
| R | Voltar à largada da fase |
| Esc | Pausar ou retomar a corrida |
| Mouse | Escolher carro, continuar pontuando ou avançar |

Também funciona com gamepad.

Para ajustar os ângulos, abra uma pista e selecione **DriftCircuit → Drift Game → Camera De Pista** no Inspector. Cada vista tem distância, altura, duração da transição e ajuste do foco próprios. O BMW já está configurado para dirigir ao selecionar **BMW E36** e aguardar **GO**.

## Como jogar

Acelere, entre na curva e aperte o freio de mão (Espaço) para começar a derrapar. Não precisa segurar a tecla: o drift continua enquanto você acelera e mantém o ângulo do carro. Os pontos sobem com a velocidade, o ângulo e o combo. Bater em algo quebra o combo.

| Pista | Nome | Meta | Tempo |
| --- | --- | ---: | ---: |
| 1 | Doca Norte | 10.000 | 60 s |
| 2 | Serra Vermelha | 30.000 | 100 s |
| 3 | Aeródromo 09 | 50.000 | 120 s |

Ao bater a meta, o jogo pergunta se você quer continuar pontuando até o tempo acabar ou ir direto para a próxima fase. Se o tempo acabar sem a meta, é derrota.

## Cenas

`MainMenu`, `CarSelect`, `Track1`, `Track2`, `Track3`, `Victory` e `Defeat`, todas em `Assets/DriftCircuit/Scenes`.

## Scripts principais

- `DriftCar.cs`: controle e física do carro.
- `DriftRound.cs`: tempo, pontuação, combo e resultado da fase.
- `DriftGame.cs`: interface, câmera, contagem de largada e troca de cenas.
- `GateController.cs`: portões que abrem quando o carro se aproxima.
- `BackgroundMusic.cs` e `ResultSound.cs`: músicas e efeitos das cenas.

## Documentação e créditos

- GDD: https://app.notion.com/p/GDD-DriftCircuit-42837648a87e819cac19f4622561232f
- Os créditos dos sons e músicas estão na seção 13 do GDD.

## Integrantes

- Felipe de Souza Santos
- Luiz Gustavo Silva Bartholo
- Vítor Tetsuya Kazuma