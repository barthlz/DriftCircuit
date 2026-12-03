using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Controle do carro: lê teclado e gamepad, aplica as forças no Rigidbody e mede a derrapagem.
// Speed, SlipAngle e IsDrifting são usados pelo DriftRound (pontos) e pelo CarVisuals (efeitos).
[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
public sealed class DriftCar : MonoBehaviour
{
    // valores ajustáveis no Inspector, dá para deixar cada carro com um jeito
    [SerializeField] private float acceleration = 13f;
    [SerializeField] private float rotationRate = 1.8f;
    [SerializeField] private float driftGrip = 0.72f;
    [SerializeField] private TrailRenderer[] skidMarks;
    [SerializeField] private WheelCollider[] drivenWheels;

    // avisa o DriftGame quando o carro bate (quebra o combo e toca o som)
    public event Action Impact;
    // false trava os comandos (contagem de largada e fim de fase)
    public bool CanDrive { get; set; } = true;
    // leituras que os outros scripts usam (HUD, pontuação e efeitos)
    public float Speed { get; private set; }
    public float SlipAngle { get; private set; }
    public float Steering { get; private set; }
    public bool Braking { get; private set; }
    public bool Handbrake { get; private set; }
    public bool IsDrifting { get; private set; }

    [SerializeField] private bool debugDrive;
    private float pedalInput;
    private bool groundContact;
    private float appliedAcceleration;
    private WheelCollider[] debugWheels;
    private Rigidbody body;
    private AudioSource engine;
    private AudioClip engineClip;
    // 0 = aderência normal, 1 = derrapando
    private float slide;
    // tempo depois de uma batida em que não conta como drift
    private float impactCooldown;

    // pega os componentes e cria o som do motor por código, sem arquivo de áudio
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        engine = GetComponent<AudioSource>();
        engineClip = AudioClip.Create("Motor", 4800, 1, 24000, false);
        var wave = new float[4800];
        // soma de três ondas senoidais, repetida em loop
        for (int i = 0; i < wave.Length; i++)
        {
            float t = i * Mathf.PI * 2f / wave.Length;
            wave[i] = .34f * Mathf.Sin(10 * t) + .2f * Mathf.Sin(20 * t) + .11f * Mathf.Sin(40 * t);
        }
        engineClip.SetData(wave, 0);
        engine.clip = engineClip;
        engine.loop = true;
        engine.volume = .08f;
        engine.Play();
    }

    // roda no passo da física. W/S viram aceleração, A/D viram giro e o Espaço inicia a derrapagem
    private void FixedUpdate()
    {
        var keys = Keyboard.current;
        var pad = Gamepad.current;
        float steer = CanDrive ? Mathf.Clamp(Axis(keys?.dKey.isPressed == true,
            keys?.aKey.isPressed == true) + (pad?.leftStick.x.ReadValue() ?? 0f), -1f, 1f) : 0f;
        float pedal = CanDrive ? Mathf.Clamp(Axis(keys?.wKey.isPressed == true,
            keys?.sKey.isPressed == true) +
            (pad?.rightTrigger.ReadValue() ?? 0f) - (pad?.leftTrigger.ReadValue() ?? 0f), -1f, 1f) : 0f;
        bool handbrake = CanDrive && (keys?.spaceKey.isPressed == true || pad?.buttonSouth.isPressed == true);

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        // velocidade só no plano horizontal
        Vector3 velocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        // velocidade para a frente: positiva indo de frente, negativa na ré
        float longitudinalSpeed = Vector3.Dot(velocity, forward);
        Steering = steer;
        Handbrake = handbrake;
        // está freando se usa o freio de mão ou se o pedal vai contra o movimento
        Braking = handbrake || pedal * longitudinalSpeed < -.5f;
        // velocidade para o lado: mostra o carro deslizando
        float lateralSpeed = Vector3.Dot(velocity, right);
        Speed = velocity.magnitude;
        // ângulo entre para onde o carro aponta e para onde ele anda de verdade. É o ângulo do drift
        float signedSlip = Mathf.Atan2(lateralSpeed, longitudinalSpeed) * Mathf.Rad2Deg;
        SlipAngle = Mathf.Abs(signedSlip);
        impactCooldown = Mathf.Max(0f, impactCooldown - Time.fixedDeltaTime);
        // raycast para baixo: só tem tração se estiver no chão
        bool grounded = Physics.Raycast(body.position, Vector3.down, .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        pedalInput = pedal;
        groundContact = grounded;
        appliedAcceleration = 0f;
        // conta como drift: no chão, sem batida recente, velocidade a partir de 6 m/s e ângulo entre 13° e 75°
        IsDrifting = CanDrive && grounded && impactCooldown <= 0f && Speed >= 6f && SlipAngle >= 13f && SlipAngle <= 75f;
        // marcas de pneu só durante o drift
        foreach (TrailRenderer mark in skidMarks)
            mark.emitting = IsDrifting;
        // o motor fica mais agudo com a velocidade e com o pedal
        engine.pitch = Mathf.Lerp(.68f, 1.9f, Speed / 34f) + Mathf.Abs(pedal) * .12f;

        // no ar não tem tração
        if (!grounded)
        {
            if (drivenWheels != null)
                foreach (var wheel in drivenWheels) wheel.motorTorque = 0f;
            return;
        }

        // freio de mão em movimento para a frente inicia a derrapagem
        bool initiateSlide = Speed > 5f && longitudinalSpeed > 0f && handbrake;
        // depois de iniciada, acelerar mantém a derrapagem (por isso não precisa segurar o Espaço)
        bool sustainSlide = slide > .3f && SlipAngle > 15f && SlipAngle < 80f && pedal > .15f;
        // slide sobe rápido ao puxar o freio de mão e desce devagar quando as condições acabam
        slide = Mathf.MoveTowards(slide, initiateSlide || sustainSlide ? 1f : 0f,
            Time.fixedDeltaTime * (initiateSlide ? 5f : 2.3f));
        // aderência lateral: alta no normal, baixa derrapando
        float grip = Mathf.Lerp(6.2f, driftGrip, slide);
        // frear com o carro indo para a frente tem 50% mais força
        float drive = pedal * (pedal < 0f && longitudinalSpeed > 1f ? 1.5f : 1f);
        // limite de velocidade na ré
        if (pedal < 0f && longitudinalSpeed < -8f)
            drive = 0f;
        // a aceleração diminui conforme a velocidade chega perto de 42
        appliedAcceleration = drive * acceleration * Mathf.Clamp01(1f - Speed / 42f);
        float chassisDrive = appliedAcceleration;
        // se o carro tem WheelColliders de tração (BMW), o motor empurra pelas rodas
        // senão a força vai direto no corpo
        if (drivenWheels != null && drivenWheels.Length > 0)
        {
            // divide a força entre as rodas e converte em torque (força × raio do pneu)
            float forcePerWheel = body.mass * appliedAcceleration / drivenWheels.Length;
            foreach (var wheel in drivenWheels) wheel.motorTorque = forcePerWheel * wheel.radius;
            chassisDrive = 0f;
        }
        // soma a aceleração para a frente, a aderência lateral e um arrasto
        // sem CanDrive o arrasto é alto e o carro para
        body.AddForce(forward * chassisDrive
            - right * (lateralSpeed * grip) - velocity * (CanDrive ? .09f : 3f), ForceMode.Acceleration);

        // quanto o carro consegue virar: nada parado e menos em alta velocidade
        float steeringAuthority = Mathf.Clamp01(Speed / 5f) * Mathf.Lerp(1f, .65f, Speed / 35f);
        // giro desejado. Na ré a direção inverte
        float yaw = steer * rotationRate * steeringAuthority * (longitudinalSpeed < -.5f ? -1f : 1f);
        // derrapando gira um pouco mais
        yaw *= Mathf.Lerp(1f, 1.35f, slide);
        // durante o drift soma um giro proporcional ao ângulo do deslize
        if (slide > 0f && longitudinalSpeed > 0f)
            yaw += Mathf.Clamp(signedSlip / 48f, -1.5f, 1.5f) * slide;
        // aplica o giro. Descontar a velocidade angular atual evita rodar sem parar
        body.AddTorque(Vector3.up * (yaw - body.angularVelocity.y) * 8f, ForceMode.Acceleration);
    }

    // painel de diagnóstico, só aparece com debugDrive marcado
    private void OnGUI()
    {
        if (!debugDrive) return;
        debugWheels ??= GetComponentsInChildren<WheelCollider>();
        float motor = 0f, brake = 0f;
        foreach (var wheel in debugWheels)
        {
            motor += wheel.motorTorque;
            brake += wheel.brakeTorque;
        }
        GUI.Box(new Rect(16, Screen.height * .40f, 380, 100),
            $"Diagnóstico  |  {Speed * 3.6f:F1} km/h\nPedal {pedalInput:F2}   Direção {Steering:F2}   Chão {groundContact}\n" +
            $"Aceleração aplicada {appliedAcceleration:F2} m/s²   Freio de mão {Handbrake}\n" +
            $"WheelColliders: motor {motor:F1} N·m   freio {brake:F1} N·m");
    }

    // +1 se só o positivo está apertado, -1 se só o negativo, 0 nos outros casos
    private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

    // usado pelo reset (R): zera o estado de drift e apaga as marcas
    public void ClearDrift()
    {
        IsDrifting = false;
        slide = 0f;
        impactCooldown = 0f;
        foreach (TrailRenderer mark in skidMarks)
            mark.Clear();
    }

    // colisões. Encostar no chão não conta como batida
    private void OnCollisionEnter(Collision collision) => CheckWallContact(collision, true);
    private void OnCollisionStay(Collision collision) => CheckWallContact(collision, false);

    // ignora o contato com o chão (normal apontando para cima), exceto se o outro objeto tiver Rigidbody (cone, barril)
    // o evento Impact só dispara na entrada. Enquanto encosta, só renova o cooldown
    private void CheckWallContact(Collision collision, bool entering)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (!collision.rigidbody && Mathf.Abs(collision.GetContact(i).normal.y) > .55f)
                continue;
            IsDrifting = false;
            impactCooldown = .4f;
            if (entering) Impact?.Invoke();
            return;
        }
    }

    // libera o clipe do motor criado por código
    private void OnDestroy() => Destroy(engineClip);
}
