# DriftCircuit

Campeonato de drift para um jogador, preparado no Unity 6.6 (`6000.6.9f1`). O projeto usa URP e o Input System.

## Jogar

Abra `Assets/DriftCircuit/Scenes/MainMenu.unity` e pressione **Play**. Escolha **Jogar** e selecione BMW E36 ou Skyline R34. As sete cenas já estão habilitadas em **File → Build Profiles → Scene List**, com `MainMenu` em primeiro lugar.

| Entrada | Ação |
| --- | --- |
| W / ↑ | Acelerar |
| S / ↓ | Frear e engatar a ré |
| A / D ou ← / → | Esterçar |
| Espaço | Freio de mão |
| R | Voltar à largada da fase |
| Enter | Confirmar a conclusão da fase |

No gamepad, use o analógico esquerdo para esterçar, RT para acelerar, LT para frear e o botão inferior para o freio de mão. A interface também aceita mouse.

Entre na curva acelerando e toque no freio de mão enquanto esterça. Solte o freio de mão e module a direção para sustentar a derrapagem. O HUD mostra os pontos, a meta, o tempo, o combo e a velocidade. A pontuação cresce por segundo com a velocidade, o ângulo e o multiplicador do combo. Quando a derrapagem termina ou há uma colisão, o combo volta a ×1 e os pontos acumulados são preservados. Voltar à largada também quebra o combo e mantém a pontuação e o cronômetro.

## Testar as fases

| Cena | Pista | Meta em 2 minutos | Ao atingir a meta |
| --- | --- | ---: | --- |
| `Track1` | Doca Norte | 4.000 | Após confirmação, abre `Track2` com o mesmo carro |
| `Track2` | Serra Vermelha | 8.000 | Após confirmação, abre `Track3` com o mesmo carro |
| `Track3` | Aeródromo 09 | 12.000 | Abre `Victory` automaticamente com som |

1. Jogue pelo menu para verificar a sequência inteira. Cada pista começa em **0 pontos, ×1 e 2:00**.
2. Nas fases 1 e 2, faça drift até a meta. Confira se **Fase concluída!** aparece com tempo restante, se o cronômetro trava e se a fase seguinte abre somente após clicar no botão ou pressionar Enter.
3. Para testar uma pista isoladamente, abra a cena correspondente e pressione **Play**. Uma sessão iniciada diretamente na pista usa o BMW E36.
4. Para testar a derrota, deixe o cronômetro chegar a zero sem atingir a meta. Em `Defeat`, confira se o som toca uma vez e clique em **Escolher carro e recomeçar**, selecione o outro carro e confira a volta à `Track1` com a pontuação zerada.

## Prefabs e código

Os prefabs BMW E36 e Skyline R34 estão em `Assets/DriftCircuit/Prefabs`. Para trocar o modelo, substitua a geometria no filho **Visual**, mantendo os componentes de física e os rastros na raiz do prefab. As exposições da garagem são cópias visuais salvas nas cenas de menu e resultado.

- `DriftCar.cs` controla o Rigidbody, as entradas, a aderência lateral, os rastros e o motor.
- `DriftRound.cs` calcula tempo, pontuação, combo e resultado da fase.
- `DriftGame.cs` controla a interface, a câmera, a seleção e a troca de cenas.
- `CircuitWorkshop.cs` gera os assets e oferece **DriftCircuit → Compilar para Windows** no Editor.

As cenas e os prefabs já estão no projeto. O comando **DriftCircuit → Gerar cenas e prefabs** recria esses assets a partir do código e pede confirmação antes de substituir as versões salvas.
