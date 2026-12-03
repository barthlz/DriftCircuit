using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Câmera da pista. Normalmente persegue o carro. Segurando ←, → ou ↓ ela dá a volta e mostra o carro pela esquerda, direita ou frente.
[Serializable]
public sealed class CameraViewController : IDisposable
{
    // ajustes de cada vista: distância, altura, tempo da transição e ajuste do foco
    [Serializable]
    public sealed class View
    {
        [Min(1)] public float distancia = 5.6f;
        public float altura = 1.3f;
        [Range(.15f,.3f)] public float transicao = .22f;
        public Vector3 ajusteDoFoco;
    }

    public View esquerda = new(), direita = new(), frente = new();
    // setas seguradas no momento. Vale a última que foi apertada
    readonly List<Key> held = new(3);
    // buffer fixo para o SphereCast (evita criar lixo todo quadro)
    readonly RaycastHit[] hits = new RaycastHit[32];
    InputAction arrows;
    Camera camera;
    Transform car;
    // caixa do carro no espaço dele, usada para calcular a distância da câmera
    Bounds size;
    Vector3 chasePosition, focus, fromOffset, fromFocus;
    float chaseYaw, fraction, duration;
    Key current;
    public bool Active => arrows != null && arrows.enabled;
    // a câmera de perseguição fica mais longe em carros mais compridos
    float ChaseDistance => 8.4f * Mathf.Max(1f, size.size.z / 4.4f);

    // guarda o carro e a câmera e mede o tamanho do carro juntando os cantos de todas as malhas
    public void Bind(Transform vehicle, Camera target)
    {
        car = vehicle;
        camera = target;
        bool first = true;
        foreach (var part in vehicle.Find("Visual").GetComponentsInChildren<MeshRenderer>())
        {
            var bounds = part.localBounds;
            for (int i=0; i<8; i++)
            {
                var signs = new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                var corner = car.InverseTransformPoint(part.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, signs)));
                if (first) { size = new Bounds(corner,Vector3.zero); first = false; }
                else size.Encapsulate(corner);
            }
        }
        // ação do Input System que escuta as três setas
        arrows = new InputAction(type: InputActionType.PassThrough) { wantsInitialStateCheck = true };
        foreach (var path in new[]{"leftArrow","rightArrow","downArrow"})
            arrows.AddBinding("<Keyboard>/"+path);
        arrows.performed += OnArrow;
        Reset();
    }

    // atualiza a lista de setas seguradas. Se soltar uma e ainda segurar outra, a outra volta a valer
    void OnArrow(InputAction.CallbackContext context)
    {
        var key = (KeyControl)context.control;
        held.Remove(key.keyCode);
        if (key.isPressed) held.Add(key.keyCode);
    }

    // volta para a perseguição, já atrás do carro (usado na largada e no R)
    public void Reset()
    {
        arrows.Disable();
        held.Clear();
        current = Key.None;
        fraction = 1;
        chaseYaw = car.eulerAngles.y;
        chasePosition = car.position - car.forward*ChaseDistance + Vector3.up*5;
        focus = car.position + car.forward*3 + Vector3.up*.55f;
        Place(chasePosition);
    }

    // todo quadro. Calcula a câmera de perseguição e, com seta segurada, faz a transição para a vista escolhida
    public void Tick(float speed, bool driving)
    {
        // só escuta as setas enquanto o carro está em movimento. Se parar, volta para a perseguição
        if (driving && !arrows.enabled) arrows.Enable();
        if (!driving && arrows.enabled) Reset();
        float dt = Time.deltaTime;
        // a câmera acompanha a direção do carro com um pouco de atraso
        chaseYaw = Mathf.LerpAngle(chaseYaw,car.eulerAngles.y,1-Mathf.Exp(-5*dt));
        Vector3 heading = Quaternion.Euler(0,chaseYaw,0)*Vector3.forward;
        chasePosition = Vector3.Lerp(chasePosition,car.position-heading*ChaseDistance+Vector3.up*5,1-Mathf.Exp(-9*dt));
        camera.fieldOfView = Mathf.Lerp(camera.fieldOfView,58+Mathf.Min(9,speed*.29f),dt*3);
        // seta que vale agora (a última segurada)
        Key next = held.Count == 0 ? Key.None : held[held.Count-1];
        // mudou a seta: guarda de onde a câmera está saindo e começa a transição
        if (next != current)
        {
            fromOffset = car.InverseTransformPoint(camera.transform.position);
            fromFocus = car.InverseTransformPoint(focus);
            duration = Settings(next == Key.None ? current : next).transicao;
            fraction = 0;
            current = next;
        }
        Vector3 offset = car.InverseTransformPoint(chasePosition);
        Vector3 aim = car.InverseTransformPoint(car.position+heading*3+Vector3.up*.55f);
        // vista escolhida: distância suficiente para o carro caber na tela
        if (current != Key.None)
        {
            var view = Settings(current);
            aim = size.center + view.ajusteDoFoco;
            bool front = current == Key.DownArrow;
            float halfWidth = front ? size.extents.x : size.extents.z;
            float depth = front ? size.extents.z : size.extents.x;
            float tangent = Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
            float fit = depth + Mathf.Max(halfWidth/Mathf.Max(.1f,camera.aspect),size.extents.y)*1.12f/tangent;
            Vector3 axis = front ? Vector3.forward : current == Key.LeftArrow ? Vector3.left : Vector3.right;
            offset = size.center + axis*Mathf.Max(fit,view.distancia*size.size.z/4.4f);
            offset.y = size.min.y + view.altura;
        }
        // durante a transição a câmera contorna o carro em arco (uma reta passaria pela cabine)
        if (fraction < 1)
        {
            fraction = Mathf.Min(1,fraction+dt/Mathf.Max(.01f,duration));
            float t = Mathf.SmoothStep(0,1,fraction);
            float angle = Mathf.LerpAngle(Bearing(fromOffset),Bearing(offset),t);
            float radius = Mathf.Lerp(new Vector2(fromOffset.x,fromOffset.z).magnitude,new Vector2(offset.x,offset.z).magnitude,t);
            offset = Quaternion.Euler(0,angle,0)*Vector3.forward*radius + Vector3.up*Mathf.Lerp(fromOffset.y,offset.y,t);
            aim = Vector3.Lerp(fromFocus,aim,t);
        }
        focus = car.TransformPoint(aim);
        Place(car.TransformPoint(offset));
    }

    View Settings(Key key) => key == Key.LeftArrow ? esquerda : key == Key.RightArrow ? direita : frente;
    static float Bearing(Vector3 offset) => Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg;

    // posiciona a câmera. Um SphereCast do carro até a posição desejada encurta o braço se tiver parede no caminho (ignora o próprio carro)
    void Place(Vector3 desired)
    {
        Vector3 origin = car.TransformPoint(size.center);
        Vector3 ray = desired-origin;
        float distance = ray.magnitude;
        if (distance < .001f) return;
        Vector3 direction = ray/distance;
        int count = Physics.SphereCastNonAlloc(origin,.25f,direction,hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for (int i=0; i<count; i++)
            if (!hits[i].collider.transform.IsChildOf(car))
                distance = Mathf.Min(distance,Mathf.Max(.02f,hits[i].distance-.05f));
        camera.transform.position = origin + direction*distance;
        camera.transform.LookAt(focus);
    }

    // libera a ação de input ao sair da cena
    public void Dispose() => arrows?.Dispose();
}
