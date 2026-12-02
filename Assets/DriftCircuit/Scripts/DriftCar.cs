using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
// Este componente transforma os comandos do piloto em movimento. Também mede a derrapagem que o placar e os efeitos visuais usam.
public sealed class DriftCar : MonoBehaviour
{
    [SerializeField] private float acceleration = 13f;
    [SerializeField] private float rotationRate = 1.8f;
    [SerializeField] private float driftGrip = 0.72f;
    [SerializeField] private TrailRenderer[] skidMarks;
    [SerializeField] private WheelCollider[] drivenWheels;

    public event Action Impact;
    public bool CanDrive { get; set; } = true;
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
    private float slide;
    private float impactCooldown;

    // O som do motor é uma pequena onda gerada na memória. Ela toca em loop e muda de tom conforme o carro ganha velocidade.
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        engine = GetComponent<AudioSource>();
        engineClip = AudioClip.Create("Motor", 4800, 1, 24000, false);
        var wave = new float[4800];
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

    // A física avança em passos de tempo regulares. É aqui que W/S viram aceleração ou frenagem, A/D pedem giro e Espaço solta a traseira.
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
        Vector3 velocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        // Projetar a velocidade na frente do carro dá um valor com sinal: positivo andando para a frente e negativo dando ré.
        float longitudinalSpeed = Vector3.Dot(velocity, forward);
        Steering = steer;
        Handbrake = handbrake;
        Braking = handbrake || pedal * longitudinalSpeed < -.5f;
        float lateralSpeed = Vector3.Dot(velocity, right);
        // O carro pode estar apontando para a saída da curva e ainda deslizar de lado.
        // É a diferença entre essas duas direções que usamos para reconhecer o drift.
        Speed = velocity.magnitude;
        float signedSlip = Mathf.Atan2(lateralSpeed, longitudinalSpeed) * Mathf.Rad2Deg;
        SlipAngle = Mathf.Abs(signedSlip);
        impactCooldown = Mathf.Max(0f, impactCooldown - Time.fixedDeltaTime);
        bool grounded = Physics.Raycast(body.position, Vector3.down, .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        pedalInput = pedal;
        groundContact = grounded;
        appliedAcceleration = 0f;
        IsDrifting = CanDrive && grounded && impactCooldown <= 0f && Speed >= 6f && SlipAngle >= 13f && SlipAngle <= 75f;
        foreach (TrailRenderer mark in skidMarks)
            mark.emitting = IsDrifting;
        engine.pitch = Mathf.Lerp(.68f, 1.9f, Speed / 34f) + Mathf.Abs(pedal) * .12f;

        if (!grounded)
        {
            if (drivenWheels != null)
                foreach (var wheel in drivenWheels) wheel.motorTorque = 0f;
            return;
        }

        bool initiateSlide = Speed > 5f && longitudinalSpeed > 0f && handbrake;
        // Depois do puxão no freio de mão, dá para sustentar a traseira no acelerador.
        bool sustainSlide = slide > .3f && SlipAngle > 15f && SlipAngle < 80f && pedal > .15f;
        slide = Mathf.MoveTowards(slide, initiateSlide || sustainSlide ? 1f : 0f,
            Time.fixedDeltaTime * (initiateSlide ? 5f : 2.3f));
        float grip = Mathf.Lerp(6.2f, driftGrip, slide);
        float drive = pedal * (pedal < 0f && longitudinalSpeed > 1f ? 1.5f : 1f);
        if (pedal < 0f && longitudinalSpeed < -8f)
            drive = 0f;
        appliedAcceleration = drive * acceleration * Mathf.Clamp01(1f - Speed / 42f);
        float chassisDrive = appliedAcceleration;
        if (drivenWheels != null && drivenWheels.Length > 0)
        {
            // No E36, o motor empurra o chão pelas rodas traseiras. Dividimos a força
            // do motor entre elas e usamos o raio do pneu para convertê-la em torque.
            float forcePerWheel = body.mass * appliedAcceleration / drivenWheels.Length;
            foreach (var wheel in drivenWheels) wheel.motorTorque = forcePerWheel * wheel.radius;
            chassisDrive = 0f;
        }
        body.AddForce(forward * chassisDrive
            - right * (lateralSpeed * grip) - velocity * (CanDrive ? .09f : 3f), ForceMode.Acceleration);

        float steeringAuthority = Mathf.Clamp01(Speed / 5f) * Mathf.Lerp(1f, .65f, Speed / 35f);
        float yaw = steer * rotationRate * steeringAuthority * (longitudinalSpeed < -.5f ? -1f : 1f);
        yaw *= Mathf.Lerp(1f, 1.35f, slide);
        if (slide > 0f && longitudinalSpeed > 0f)
            yaw += Mathf.Clamp(signedSlip / 48f, -1.5f, 1.5f) * slide;
        body.AddTorque(Vector3.up * (yaw - body.angularVelocity.y) * 8f, ForceMode.Acceleration);
    }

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

    private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

    public void ClearDrift()
    {
        IsDrifting = false;
        slide = 0f;
        impactCooldown = 0f;
        foreach (TrailRenderer mark in skidMarks)
            mark.Clear();
    }

    private void OnCollisionEnter(Collision collision) => CheckWallContact(collision, true);
    private void OnCollisionStay(Collision collision) => CheckWallContact(collision, false);

    // Uma roda apoiada no asfalto também gera contato. A direção da normal ajuda a distinguir esse apoio de uma pancada lateral.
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

    private void OnDestroy() => Destroy(engineClip);
}
