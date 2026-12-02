using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
// A física já decidiu para onde o carro vai. Aqui usamos esse movimento para esterçar as rodas, inclinar a carroceria e desenhar os efeitos dos pneus.
public sealed class CarVisuals : MonoBehaviour
{
    [Serializable]
    public class Wheel
    {
        public Transform mesh;
        public WheelCollider sensor;
        public TrailRenderer trail;
        public bool front;
        [Min(.05f)] public float radius = .325f;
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
    int brakeSlot = -1;
    Rigidbody chassis;
    DriftCar driver;
    Vector3 previousVelocity;
    Quaternion bodyRest;
    float steer, pitch, roll;
    MaterialPropertyBlock lampBlock;
    public bool Frozen;

    void Start()
    {
        chassis = GetComponent<Rigidbody>();
        driver = GetComponent<DriftCar>();
        if (!bodywork) bodywork = transform.Find("Visual");
        if (wheels == null || wheels.Length == 0)
            wheels = CoupeDetails.Prepare(bodywork, name.StartsWith("BMW"), out brakeLamps);
        if (bodywork) bodyRest = bodywork.localRotation;
        previousVelocity = chassis.linearVelocity;
        lampBlock = new MaterialPropertyBlock();
        if (brakeAtlas)
            brakeSlot = System.Array.FindIndex(brakeAtlas.sharedMaterials, m => m && m.name == "Taillight_Red");
        foreach (var wheel in wheels)
        {
            if (!wheel.mesh) continue;
            wheel.mesh.SetParent(transform, true);
            wheel.axlePosition = wheel.mesh.localPosition;
            // A carroceria inclina nas curvas. A roda continua apoiada na pista e guarda a orientação do Blender.
            wheel.rest = Quaternion.Inverse(transform.rotation) * wheel.mesh.rotation;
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

    // A fumaça nasce junto ao pneu e fica no espaço da pista. Por isso a nuvem já emitida pode ficar para trás enquanto o carro segue.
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
        rise.y = .8f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .7f, 1, 3.8f));
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var emission = ps.emission;
        emission.rateOverTime = 0;
        node.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("DriftSmoke");
        ps.Play();
        return ps;
    }

    // A diferença entre a velocidade atual e a anterior indica para onde o peso parece ir. Frear inclina a frente; fazer uma curva inclina a carroceria de lado.
    void FixedUpdate()
    {
        if (!driver || !chassis) return;
        var acceleration = transform.InverseTransformDirection((chassis.linearVelocity - previousVelocity) / Time.fixedDeltaTime);
        previousVelocity = chassis.linearVelocity;
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(-acceleration.z * .23f, -3, 4), .12f);
        roll = Mathf.Lerp(roll, Mathf.Clamp(acceleration.x * .25f, -4, 4), .12f);
    }

    void LateUpdate()
    {
        if (Frozen || !driver || wheels == null) return;
        float dt = Time.deltaTime;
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
            if (sensor)
            {
                sensor.steerAngle = yaw;
                sensor.GetWorldPose(out position, out _);
                grounded = sensor.GetGroundHit(out var hit);
                contact = hit.point;
                if (grounded) slip = Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip));
            }
            float reach = wheel.radius + (sensor ? sensor.suspensionDistance : .24f);
            if (!grounded && Physics.Raycast(wheel.mount.position, -transform.up, out var ground,
                    reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && ground.rigidbody != chassis)
            {
                contact = ground.point;
                grounded = true;
            }
            var local = transform.InverseTransformDirection(chassis.GetPointVelocity(position));
            bool sliding = driver.IsDrifting || (!wheel.front && driver.Handbrake && Mathf.Abs(local.z) > 4f);
            float slide = grounded && sliding ? Mathf.Clamp01(Mathf.Max(slip, Mathf.Abs(local.x) / 12f)) : 0f;
            if (grounded)
            {
                float travel = Mathf.Clamp((pitch * (wheel.front ? 1f : -1f)
                    + roll * Mathf.Sign(wheel.mesh.localPosition.x)) * .008f, -.045f, .045f);
                position = contact + transform.up * (wheel.radius + travel);
            }
            // A distância percorrida dividida pelo raio dá o giro em radianos. O sinal da velocidade faz a animação inverter naturalmente na ré.
            wheel.angle = (wheel.angle + local.z * (1 + slide * .85f) / Mathf.Max(.05f,wheel.radius) * Mathf.Rad2Deg * dt) % 360f;
            // O contato vem do último passo da física. Durante o drift ele pode já
            // ter ficado para trás. Só a altura do contato move a roda no eixo.
            Vector3 center = wheel.axlePosition;
            float travelLimit = sensor ? sensor.suspensionDistance : .12f;
            center.y += Mathf.Clamp(transform.InverseTransformPoint(position).y - center.y, -travelLimit, travelLimit);
            wheel.mesh.SetLocalPositionAndRotation(center, Quaternion.Euler(0,yaw,0) * Quaternion.Euler(wheel.angle,0,0) * wheel.rest);
            var emission = wheel.smoke.emission;
            emission.rateOverTime = slide * 32f;
            if (grounded) wheel.smoke.transform.position = contact + transform.up * .04f;
            if (grounded && wheel.trail) wheel.trail.transform.position = contact + transform.up * .012f;
            var main = wheel.smoke.main;
            main.startColor = new Color(.86f,.87f,.88f,slide * .62f);
        }
        if (brakeSlot >= 0)
        {
            brakeAtlas.GetPropertyBlock(lampBlock, brakeSlot);
            lampBlock.SetColor("_EmissionColor", Color.red * (driver.Braking ? 3.5f : .65f));
            brakeAtlas.SetPropertyBlock(lampBlock, brakeSlot);
        }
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
