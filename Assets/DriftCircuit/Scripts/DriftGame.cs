using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

// Este script liga a corrida às telas. O carro informa como está andando, DriftRound calcula o placar e DriftGame mostra o resultado ao jogador.
public sealed class DriftGame : MonoBehaviour
{
    public const string DriveHelp = "WASD dirige  ·  Espaço derrapa  ·  R reposiciona  ·  Segure ←/→/↓: câmera";
    private static readonly CultureInfo ScoreCulture = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Color Ink = new(.035f, .055f, .083f, .96f);
    private static readonly Color Paper = new(.93f, .96f, 1f);
    private static readonly Color Muted = new(.64f, .73f, .81f);
    private static readonly Color Lime = new(.80f, 1f, .33f);
    private static readonly Color Coral = new(1f, .44f, .32f);

    [SerializeField] private int stage;
    [SerializeField] private string trackName;
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private Transform startingGrid;
    [SerializeField] private DriftCar[] cars;
    [SerializeField] private GameObject[] displayCars;   // 0 = BMW, 1 = Skyline
    [SerializeField] private Transform displayPoint;
    [SerializeField] private AudioClip impactClip;
    [SerializeField] private Animator startGate;

    private static int selectedCar;
    private static int lastStage;
    private static float lastScore;

    private Font font;
    private RectTransform canvas;
    private RectTransform overlay;
    private Text score, time, combo, speed;
    private Image progress;
    private DriftCar car;
    private DriftRound round;
    private Action accept;
    private float lastImpact = -10f;
    [SerializeField] private CameraViewController cameraDePista = new();
    private bool loading;
    private RectTransform targetPanel;
    private bool targetPrompted;
    private bool countingDown;
    private RectTransform pausePanel;
    private bool isPaused, cursorBeforePause;
    private CursorLockMode lockBeforePause;
    private int lastPauseFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    // Ao iniciar uma sessão, limpamos a escolha e o resultado anteriores. Durante as trocas de cena, esses dados continuam disponíveis.
    private static void ClearSession()
    {
        selectedCar = 0;
        lastStage = 0;
        lastScore = 0f;
    }

    // A pista precisa de um carro na posição de largada. Já o menu, a seleção e o resultado usam o nome da cena para montar a tela correspondente.
    private void Start()
    {
        CreateCanvas();
        gameObject.AddComponent<CarLighting>().Configure(sceneCamera, startingGrid);
        if (stage > 0)
        {
            round = new DriftRound(stage);
            car = Instantiate(cars[selectedCar], startingGrid.position, startingGrid.rotation);
            car.Impact += HandleImpact;
            cameraDePista.Bind(car.transform, sceneCamera);
            ShowHud();
            StartCoroutine(Countdown());
            return;
        }

        switch (gameObject.scene.name)
        {
            case "MainMenu": ShowMainMenu(); break;
            case "CarSelect": ShowCarSelect(); break;
            case "Victory": ShowResult(true); break;
            case "Defeat": ShowResult(false); break;
        }
    }

    // A cada quadro, lemos os comandos e consultamos a rodada. O mesmo valor de Score que decide a meta aparece no HUD.
    private void Update()
    {
        if (loading)
            return;

        var keys = Keyboard.current;
        bool escape = keys?.escapeKey.wasPressedThisFrame == true;
        if (isPaused)
        {
            if (escape) ResumeRace();
            return;
        }
        if (keys?.enterKey.wasPressedThisFrame == true)
            accept?.Invoke();
        if (round == null || loading)
            return;

        if (round.State == DriftRound.Outcome.Running)
        {
            if (!countingDown && keys?.rKey.wasPressedThisFrame == true)
                ResetCar();
            if (!countingDown)
                round.Tick(Time.deltaTime, car.IsDrifting, car.Speed, car.SlipAngle);
            if (round.State == DriftRound.Outcome.Complete)
            CompleteStage();

            else if (round.State == DriftRound.Outcome.Defeat)
            {
                lastStage = stage;
                lastScore = round.Score;
                Load("Defeat");
            }
            else if (round.TargetReached && !targetPrompted)
                    ShowTargetChoice();
            else if (escape && !targetPanel && !countingDown && lastPauseFrame != Time.frameCount)
                PauseRace();
        }

        score.text = Format(round.Score);
        int seconds = Mathf.CeilToInt(round.Remaining);
        time.text = $"{seconds / 60:00}:{seconds % 60:00}";
        time.color = seconds <= 15 ? Coral : Paper;
        combo.text = Time.time - lastImpact < .75f ? "×1,0  IMPACTO" : $"×{round.Combo.ToString("0.0", ScoreCulture)}";
        combo.color = Time.time - lastImpact < .75f ? Coral : car.IsDrifting ? Lime : Paper;
        speed.text = $"{Mathf.RoundToInt(car.Speed * 3.6f):000} km/h";
        progress.fillAmount = Mathf.Clamp01(round.Score / round.Target);
    }

    // A câmera acompanha o carro depois que ele se moveu naquele quadro; assim o enquadramento usa a posição mais recente.
    private void LateUpdate()
    {
        if (car && !loading && Time.timeScale > 0f)
            cameraDePista.Tick(car.Speed, !countingDown && round.State == DriftRound.Outcome.Running);
        else if (car && targetPanel && cameraDePista.Active)
            cameraDePista.Reset();
    }

    // O relógio e a física usam o tempo do jogo. Zerá-lo congela a corrida, mas a interface ainda recebe Esc e cliques.
    private void PauseRace()
    {
        isPaused = true;
        cursorBeforePause = Cursor.visible;
        lockBeforePause = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0;
        AudioListener.pause = true;
        if (pausePanel) { pausePanel.gameObject.SetActive(true); return; }
        pausePanel = Panel("Pausa",canvas,Vector2.zero,Rect.zero,new Color(0,0,0,.72f));
        pausePanel.anchorMax = Vector2.one;
        pausePanel.offsetMin = pausePanel.offsetMax = Vector2.zero;
        pausePanel.GetComponent<Image>().raycastTarget = true;
        var box = Panel("Painel",pausePanel,new(.5f,.5f),new(0,0,380,254),Ink);
        Label(box,"Pausado",new(30,18,320,60),42,Paper,FontStyle.Bold);
        MenuButton(box,"Continuar",new(30,96,320,56),ResumeRace);
        MenuButton(box,"Reiniciar fase",new(30,168,320,56),()=>Load(gameObject.scene.name),false);
    }

    private void ResumeRace()
    {
        if (!isPaused) return;
        isPaused = false;
        lastPauseFrame = Time.frameCount;
        // O botão que recebeu o clique vai sumir. Devolvemos o foco antes de esconder o painel.
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        if (pausePanel) pausePanel.gameObject.SetActive(false);
        Time.timeScale = 1;
        AudioListener.pause = false;
        Cursor.lockState = lockBeforePause;
        Cursor.visible = cursorBeforePause;
    }

    // Uma batida interrompe a sequência. Os pontos que o piloto já conquistou continuam no placar.
    private void HandleImpact()
    {
        if (impactClip && Time.time - lastImpact > .4f)
        AudioSource.PlayClipAtPoint(impactClip, car.transform.position, .8f);
        round.BreakCombo();
        lastImpact = Time.time;
    }

    // R é um resgate: leva o carro de volta à largada e tira o embalo da batida. A rodada continua com o tempo que restava.
    private void ResetCar()
    {
        var body = car.GetComponent<Rigidbody>();
        body.position = startingGrid.position;
        body.rotation = startingGrid.rotation;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        car.ClearDrift();
        round.BreakCombo();
        cameraDePista.Reset();
    }

    private void CompleteStage()
    {
        car.CanDrive = false;
        lastStage = stage;
        lastScore = round.Score;
        if (stage == 3)
        {
            Load("Victory");
            return;
        }
        accept = () => Load($"Track{stage + 1}");
        var panel = Panel("Fase concluída", canvas, new(.5f, .5f), new(0, 0, 500, 238), Ink);
        Panel("Destaque", panel, new(0, 1), new(0, 0, 500, 4), Lime);
        Label(panel, "META ATINGIDA", new(24, 24, 452, 22), 15, Lime, FontStyle.Bold);
        Label(panel, "Fase concluída!", new(24, 52, 452, 55), 43, Paper, FontStyle.Bold);
        Label(panel, $"{Format(round.Score)} pontos em {trackName}", new(24, 115, 452, 28), 19, Muted);
        MenuButton(panel, "Próxima fase", new(24, 162, 300, 49), accept);
        Label(panel, "ENTER", new(344, 162, 80, 49), 14, Muted);
    }

    // A meta pode chegar antes do fim do tempo. Este painel dá ao piloto a escolha entre aproveitar o restante da corrida e encerrar a fase.
    private void ShowTargetChoice()
    {
        targetPrompted = true;
        Time.timeScale = 0f;
        accept = ContinueRun;
        targetPanel = Panel("Meta atingida", canvas, new(.5f, .5f), new(0, 0, 500, 238), Ink);
        Panel("Destaque", targetPanel, new(0, 1), new(0, 0, 500, 4), Lime);
        Label(targetPanel, "META ATINGIDA", new(24, 24, 452, 22), 15, Lime, FontStyle.Bold);
        Label(targetPanel, $"{Format(round.Score)} pontos", new(24, 52, 452, 55), 43, Paper, FontStyle.Bold);
        Label(targetPanel, "Deseja continuar pontuando até o tempo acabar?", new(24, 115, 452, 28), 19, Muted);
        MenuButton(targetPanel, "Continuar", new(24, 162, 200, 49), ContinueRun, false);
        MenuButton(targetPanel, stage == 3 ? "Finalizar" : "Próxima fase", new(240, 162, 236, 49), FinishNow);
    }

    private void ContinueRun()
    {
        accept = null;
        Destroy(targetPanel.gameObject);
        Time.timeScale = 1f;
    }

    private void FinishNow()
    {
        lastStage = stage;
        lastScore = round.Score;
        Load(stage == 3 ? "Victory" : $"Track{stage + 1}");
    }

    // O Canvas guarda os campos que vão mudar durante a corrida. Depois, basta atualizar o texto ou o preenchimento da barra.
    private void ShowHud()
    {
        var stagePanel = Panel("Pontuação", canvas, new(0, 1), new(22, 22, 310, 154), Ink);
        Label(stagePanel, $"{stage}/3   {trackName.ToUpperInvariant()}", new(16, 12, 278, 22), 15, Lime, FontStyle.Bold);
        score = Label(stagePanel, "0", new(16, 36, 278, 48), 39, Paper, FontStyle.Bold);
        Label(stagePanel, $"META  {Format(round.Target)} PTS", new(16, 86, 278, 23), 15, Muted, FontStyle.Bold);
        var bar = Panel("Trilho da meta", stagePanel, new(0, 1), new(16, 116, 278, 7), new(.19f, .26f, .32f));
        progress = Panel("Progresso", bar, new(0, 1), new(0, 0, 278, 7), Lime).GetComponent<Image>();
        progress.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width,
            Texture2D.whiteTexture.height), new Vector2(.5f, .5f));
        progress.type = Image.Type.Filled;
        progress.fillMethod = Image.FillMethod.Horizontal;
        progress.fillAmount = 0f;

        var clockPanel = Panel("Cronômetro", canvas, new(1, 1), new(-212, 22, 190, 115), Ink);
        Label(clockPanel, "TEMPO RESTANTE", new(16, 12, 158, 21), 14, Muted, FontStyle.Bold);
        time = Label(clockPanel, "02:00", new(16, 35, 158, 55), 40, Paper, FontStyle.Bold);

        var status = Panel("Estado do carro", canvas, new(1, 0), new(-249, -138, 227, 116), Ink);
        Label(status, "COMBO", new(16, 10, 195, 18), 13, Muted, FontStyle.Bold);
        combo = Label(status, "×1,0", new(16, 29, 195, 31), 23, Paper, FontStyle.Bold);
        speed = Label(status, "000 km/h", new(16, 62, 195, 42), 25, Paper, FontStyle.Bold);
        var help = Panel("Controles", canvas, new(0, 0), new(22, -60, 590, 38), Ink);
        Label(help, DriveHelp, new(14, 0, 565, 38), 15, Muted);
    }
    // A contagem deixa o jogador ver a largada antes de liberar os comandos do carro.
    private IEnumerator Countdown()
    {
        countingDown = true;
        car.CanDrive = false;
        var box = Panel("Contagem", canvas, new(.5f, .5f), new(0, 0, 500, 240), Color.clear);
        var text = Label(box, "3", new(0, 0, 500, 240), 170, Paper, FontStyle.Bold);
        text.alignment = TextAnchor.MiddleCenter;

        foreach (string step in new[] { "3", "2", "1" })
        {
            text.text = step;
            yield return new WaitForSeconds(1f);
        }

        text.text = "GO";
        text.color = Lime;
        car.CanDrive = true;
        countingDown = false;
        if (startGate) startGate.SetTrigger("Abrir");

        yield return new WaitForSeconds(.8f);
        Destroy(box.gameObject);
    }

    private void ShowMainMenu()
    {
        MakeShell("DriftCircuit", "Três pistas. Dois carros.");
        accept = () => Load("CarSelect");
        Label(overlay, "W acelera, S freia, A/D vira, Espaço derrapa", new(40,296,470,24), 16, Paper);
        Label(overlay, "Câmera: segure ←, → ou ↓", new(40,325,470,24), 16, Paper);
        MenuButton(overlay, "Jogar", new(40, 358, 334, 58), accept);
        MenuButton(overlay, "Sair", new(40, 430, 334, 49), Application.Quit, false);
    }

    private void ShowCarSelect()
    {
        MakeShell("Escolha seu carro", "O carro escolhido segue com você nas três fases.");
        MenuButton(overlay, "BMW E36   ·   Ágil", new(40, 320, 370, 57), () => StartRun(0));
        MenuButton(overlay, "Skyline R34   ·   Estável", new(40, 390, 370, 57), () => StartRun(1));
        MenuButton(overlay, "Voltar", new(40, 473, 370, 45), () => Load("MainMenu"), false);
    }

    private void ShowResult(bool won)
    {
        if (!won || selectedCar != 0) ShowSelectedCar();
        string summary = lastStage > 0 ? $"Fase {lastStage}/3  ·  {Format(lastScore)} pontos" : "DriftCircuit";
        MakeShell(won ? "Vitória!" : "Você perdeu", won ? "Você completou as três pistas." : "O tempo acabou antes da meta.", won ? Lime : Coral);
        if (won && selectedCar == 0) GetComponent<VictoryShowroom>().Mostrar(displayCars[0], true, sceneCamera, overlay);
        Label(overlay, summary, new(40, 307, 470, 35), 23, Paper, FontStyle.Bold);
        accept = () => Load("CarSelect");
        MenuButton(overlay, "Escolher carro e recomeçar", new(40, 366, 430, 57), accept);
        MenuButton(overlay, "Menu principal", new(40, 439, 430, 45), () => Load("MainMenu"), false);
    }

    private void ShowSelectedCar()
    {
        if (displayCars == null || selectedCar >= displayCars.Length || !displayCars[selectedCar])
        return;
        Vector3 position = displayPoint ? displayPoint.position : Vector3.zero;
        Quaternion rotation = displayPoint ? displayPoint.rotation : Quaternion.identity;
        if (selectedCar == 0)
        {
            var parked = Instantiate(displayCars[0].transform.Find("Visual"), position, Quaternion.Euler(0,32,0));
            float bottom = float.PositiveInfinity;
            foreach (var part in parked.GetComponentsInChildren<MeshRenderer>())
                if (part.name.StartsWith("Wheel_")) bottom = Mathf.Min(bottom,part.bounds.min.y);
            parked.position += Vector3.up * (GameObject.Find("Garagem/Piso").GetComponent<Renderer>().bounds.max.y - bottom);
            return;
        }
        var model = Instantiate(displayCars[selectedCar], position, rotation);

        var visuals = model.GetComponentInChildren<CarVisuals>();
        if (visuals) visuals.Frozen = true;
        else CoupeDetails.Prepare(model.transform, selectedCar == 0, out _);

        foreach (var drive in model.GetComponentsInChildren<DriftCar>()) drive.enabled = false; // para de ler o teclado
        foreach (var wheel in model.GetComponentsInChildren<WheelCollider>()) wheel.enabled = false;
        foreach (var body in model.GetComponentsInChildren<Rigidbody>()) body.isKinematic = true;
        foreach (var sound in model.GetComponentsInChildren<AudioSource>()) sound.Stop();
    }

    private void MakeShell(string title, string subtitle, Color? accent = null)
    {
        overlay = Panel("Menu", canvas, new(0, .5f), new(32, 0, 530, 580), Ink);
        Color highlight = accent ?? Lime;
        Panel("Faixa", overlay, new(0, 1), new(0, 0, 530, 5), highlight);
        Label(overlay, "DRIFTCIRCUIT  /  CAMPEONATO", new(40, 46, 450, 26), 15, highlight, FontStyle.Bold);
        var heading = Label(overlay, title, new(40, 109, 465, 140), 62, Paper, FontStyle.Bold);
        heading.resizeTextForBestFit = true;
        heading.resizeTextMinSize = 42;
        heading.resizeTextMaxSize = 62;
        Label(overlay, subtitle, new(40, 257, 458, 39), 20, Muted);
    }

    private void StartRun(int index)
    {
        selectedCar = index;
        lastStage = 0;
        lastScore = 0f;
        Load("Track1");
    }

    // Dois eventos podem pedir a mesma troca de cena. A flag loading deixa apenas o primeiro pedido seguir.
    private void Load(string scene)
    {
        if (loading)
            return;
        loading = true;
        ResumeRace();
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    private void CreateCanvas()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var root = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvas = (RectTransform)root.transform;
        var events = new GameObject("Controles da interface", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.transform.SetParent(transform, false);
    }

    private static RectTransform Place(string name, RectTransform parent, Vector2 anchor, Rect rect)
    {
        var element = new GameObject(name, typeof(RectTransform));
        var transform = (RectTransform)element.transform;
        transform.SetParent(parent, false);
        transform.anchorMin = transform.anchorMax = anchor;
        transform.pivot = new Vector2(anchor.x == .5f ? .5f : 0f, anchor.y == .5f ? .5f : 1f);
        transform.anchoredPosition = new Vector2(rect.x, -rect.y);
        transform.sizeDelta = rect.size;
        return transform;
    }

    private static RectTransform Panel(string name, RectTransform parent, Vector2 anchor, Rect rect, Color color)
    {
        var transform = Place(name, parent, anchor, rect);
        var image = transform.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return transform;
    }

    private Text Label(RectTransform parent, string value, Rect rect, int size, Color color, FontStyle style = FontStyle.Normal)
    {
        var element = Place(value, parent, new(0, 1), rect);
        var label = element.gameObject.AddComponent<Text>();
        label.text = value;
        label.font = font;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAnchor.MiddleLeft;
        label.raycastTarget = false;
        return label;
    }

    private void MenuButton(RectTransform parent, string title, Rect rect, Action action, bool primary = true)
    {
        var element = Panel(title, parent, new(0, 1), rect, Color.white);
        var image = element.GetComponent<Image>();
        image.raycastTarget = true;
        var button = element.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Color baseColor = primary ? Lime : new(.17f, .23f, .31f);
        button.colors = new ColorBlock
        {
            normalColor = baseColor, highlightedColor = Color.Lerp(baseColor, Paper, .3f),
            pressedColor = Color.Lerp(baseColor, Ink, .25f), selectedColor = Color.Lerp(baseColor, Paper, .2f),
            disabledColor = Muted, colorMultiplier = 1f, fadeDuration = .08f
        };
        Label(element, title, new(17, 0, rect.width - 32, rect.height), 21, primary ? Ink : Paper, FontStyle.Bold);
        button.onClick.AddListener(() => action());
    }

    private static string Format(float points) => Mathf.FloorToInt(points).ToString("N0", ScoreCulture);

    private void OnDestroy()
    {
        ResumeRace();
        cameraDePista.Dispose();
        if (car != null)
            car.Impact -= HandleImpact;
        if (progress != null)
            Destroy(progress.sprite);
    }
}
