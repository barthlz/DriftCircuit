using System;
using UnityEngine;

// Parte visual do carro: gira e esterça as rodas, inclina a carroceria, faz a fumaça do drift e acende a luz de freio.
// A física é toda do DriftCar. Aqui só mexe a parte visual do carro.
[RequireComponent(typeof(Rigidbody))]
public sealed class CarVisuals : MonoBehaviour
{
    // dados de cada roda: peça do modelo, sensor do WheelCollider, rastro e raio da roda. O eixo é a posição da roda no modelo.
    [Serializable]
    public class Wheel
    {
        public Transform mesh;
        public WheelCollider sensor;
        public TrailRenderer trail;
        public bool front;
        [Min(.05f)] public float radius = .325f;
        // os campos abaixo são preenchidos por código no Start
        [NonSerialized] public Transform mount;
        [NonSerialized] public ParticleSystem smoke;
        [NonSerialized] public Quaternion rest;
        [NonSerialized] public Vector3 axlePosition;
        [NonSerialized] public float angle;
    }
    public Transform bodywork;
    public Wheel[] wheels;
    public Renderer[] brakeLamps;
    public Renderer brakeAtlas;
    // posição do material da lanterna no modelo da BMW (atlas). -1 se não existir
    int brakeSlot = -1;
    Rigidbody chassis;
    DriftCar driver;
    Vector3 previousVelocity;
    Quaternion bodyRest;
    float steer, pitch, roll;
    MaterialPropertyBlock lampBlock;
    // true nas telas de resultado: o carro fica parado e as rodas não se mexem
    public bool Frozen;

    // acha as peças do carro e prepara cada roda: guarda a posição do eixo e cria a fumaça
    void Start()
    {
        chassis = GetComponent<Rigidbody>();
        driver = GetComponent<DriftCar>();
        // o modelo fica num filho chamado Visual
        if (!bodywork) bodywork = transform.Find("Visual");
        // sem rodas configuradas no Inspector, procura as peças pelo nome (CoupeDetails)
        if (wheels == null || wheels.Length == 0)
            wheels = CoupeDetails.Prepare(bodywork, name.StartsWith("BMW"), out brakeLamps);
        if (bodywork) bodyRest = bodywork.localRotation;
        previousVelocity = chassis.linearVelocity;
        lampBlock = new MaterialPropertyBlock();
        if (brakeAtlas)
            brakeSlot = System.Array.FindIndex(brakeAtlas.sharedMaterials, m => m && m.name == "Taillight_Red");
        // configura uma roda por vez
        foreach (var wheel in wheels)
        {
            if (!wheel.mesh) continue;
            // tira a roda de dentro do Visual para a carroceria poder inclinar sem arrastar a roda
            wheel.mesh.SetParent(transform, true);
            wheel.axlePosition = wheel.mesh.localPosition;
            // guarda a rotação original da roda no modelo para girar a partir dela
            wheel.rest = Quaternion.Inverse(transform.rotation) * wheel.mesh.rotation;
            // sem WheelCollider, cria um ponto de apoio um pouco acima da roda para o raycast
            if (!wheel.sensor)
            {
                var mount = new GameObject("Sensor " + wheel.mesh.name).transform;
                mount.SetParent(transform, false);
                mount.position = wheel.mesh.position + transform.up * .12f;
                wheel.mount = mount;
            }
            else
                wheel.mount = wheel.sensor.transform;
            wheel.smoke = MakeSmoke(wheel.mount);
        }
    }

    // cria a fumaça de uma roda por código. Ela fica no espaço do mundo,
    // então a nuvem que já saiu fica para trás enquanto o carro segue
    static ParticleSystem MakeSmoke(Transform parent)
    {
        var node = new GameObject("Fumaça");
        node.transform.SetParent(parent, false);
        var ps = node.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.45f, .9f);
        main.startSize = new ParticleSystem.MinMaxCurve(.19f, .36f);
        main.startSpeed = 0;
        main.maxParticles = 32;
        var shape = ps.shape;
        shape.enabled = false;
        var rise = ps.velocityOverLifetime;
        rise.enabled = true;
        rise.space = ParticleSystemSimulationSpace.World;
        // a fumaça sobe devagar
        rise.y = .8f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        // cresce de 0,7 a 3,8 vezes o tamanho inicial durante a vida
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .7f, 1, 3.8f));
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        // começa quase opaca e some no fim
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var emission = ps.emission;
        // começa sem emitir. O LateUpdate liga conforme o deslize
        emission.rateOverTime = 0;
        // o material DriftSmoke vem da pasta Resources
        node.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("DriftSmoke");
        ps.Play();
        return ps;
    }

    // estima a aceleração pela diferença de velocidade entre dois passos da física.
    // Freada inclina a frente (pitch) e curva inclina de lado (roll)
    void FixedUpdate()
    {
        if (!driver || !chassis) return;
        var acceleration = transform.InverseTransformDirection((chassis.linearVelocity - previousVelocity) / Time.fixedDeltaTime);
        previousVelocity = chassis.linearVelocity;
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(-acceleration.z * .23f, -3, 4), .12f);
        roll = Mathf.Lerp(roll, Mathf.Clamp(acceleration.x * .25f, -4, 4), .12f);
    }

    // roda depois da física. Posiciona e gira cada roda, inclina a carroceria,
    // controla fumaça, rastro e luz de freio
    void LateUpdate()
    {
        // Frozen = telas de resultado, nada se mexe
        if (Frozen || !driver || wheels == null) return;
        float dt = Time.deltaTime;
        // o esterço visual vai atrás do comando aos poucos (até 32°)
        steer = Mathf.MoveTowards(steer, driver.Steering * 32f, 160f * dt);
        if (bodywork) bodywork.localRotation = bodyRest * Quaternion.Euler(pitch, 0, roll);
        foreach (var wheel in wheels)
        {
            if (!wheel.mesh || !wheel.mount) continue;
            var sensor = wheel.sensor;
            float yaw = wheel.front ? steer : 0f;
            Vector3 position = wheel.mount.position - transform.up * .12f;
            Vector3 contact = position;
            bool grounded = false;
            float slip = 0f;
            // com WheelCollider, pega a pose e o contato com o chão do próprio sensor
            if (sensor)
            {
                sensor.steerAngle = yaw;
                sensor.GetWorldPose(out position, out _);
                grounded = sensor.GetGroundHit(out var hit);
                contact = hit.point;
                if (grounded) slip = Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip));
            }
            // sem contato do WheelCollider, tenta achar o chão com um raycast
            float reach = wheel.radius + (sensor ? sensor.suspensionDistance : .24f);
            if (!grounded && Physics.Raycast(wheel.mount.position, -transform.up, out var ground,
                    reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && ground.rigidbody != chassis)
            {
                contact = ground.point;
                grounded = true;
            }
            // velocidade do ponto da roda no espaço do carro (z = frente, x = lado)
            var local = transform.InverseTransformDirection(chassis.GetPointVelocity(position));
            // a roda desliza no drift, ou com o freio de mão nas traseiras
            bool sliding = driver.IsDrifting || (!wheel.front && driver.Handbrake && Mathf.Abs(local.z) > 4f);
            // intensidade do deslize de 0 a 1, usada na fumaça e no giro da roda
            float slide = grounded && sliding ? Mathf.Clamp01(Mathf.Max(slip, Mathf.Abs(local.x) / 12f)) : 0f;
            if (grounded)
            {
                float travel = Mathf.Clamp((pitch * (wheel.front ? 1f : -1f)
                    + roll * Mathf.Sign(wheel.mesh.localPosition.x)) * .008f, -.045f, .045f);
                position = contact + transform.up * (wheel.radius + travel);
            }
            // giro da roda = distância percorrida ÷ raio. Na ré o sinal inverte sozinho
            // deslizando a roda gira um pouco mais rápido
            wheel.angle = (wheel.angle + local.z * (1 + slide * .85f) / Mathf.Max(.05f,wheel.radius) * Mathf.Rad2Deg * dt) % 360f;
            // só a altura da roda acompanha o chão. A posição no eixo continua a do modelo
            Vector3 center = wheel.axlePosition;
            float travelLimit = sensor ? sensor.suspensionDistance : .12f;
            center.y += Mathf.Clamp(transform.InverseTransformPoint(position).y - center.y, -travelLimit, travelLimit);
            wheel.mesh.SetLocalPositionAndRotation(center, Quaternion.Euler(0,yaw,0) * Quaternion.Euler(wheel.angle,0,0) * wheel.rest);
            // fumaça proporcional ao deslize. Fumaça e rastro seguem o ponto de contato
            var emission = wheel.smoke.emission;
            emission.rateOverTime = slide * 32f;
            if (grounded) wheel.smoke.transform.position = contact + transform.up * .04f;
            if (grounded && wheel.trail) wheel.trail.transform.position = contact + transform.up * .012f;
            var main = wheel.smoke.main;
            main.startColor = new Color(.86f,.87f,.88f,slide * .62f);
        }
        // luz de freio da BMW (material do atlas), mais forte ao frear
        if (brakeSlot >= 0)
        {
            brakeAtlas.GetPropertyBlock(lampBlock, brakeSlot);
            lampBlock.SetColor("_EmissionColor", Color.red * (driver.Braking ? 3.5f : .65f));
            brakeAtlas.SetPropertyBlock(lampBlock, brakeSlot);
        }
        // luzes de freio dos carros feitos com primitivas
        if (brakeLamps == null) return;
        foreach (var lamp in brakeLamps)
        {
            if (!lamp) continue;
            lamp.GetPropertyBlock(lampBlock);
            lampBlock.SetColor("_EmissionColor", new Color(1,.025f,.012f) * (driver.Braking ? 5f : .55f));
            lamp.SetPropertyBlock(lampBlock);
        }
    }
}
