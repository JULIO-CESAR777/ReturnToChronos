using UnityEngine;

[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public class VidaRecogible : MonoBehaviour
{
    [Min(1)] [SerializeField] private int cantidadCuracion = 25;
    [Min(1f)] [SerializeField] private float tiempoEnSuelo = 30f;
    [SerializeField] private LayerMask capasSuelo = ~0;
    [Min(0f)] [SerializeField] private float alturaSobreSuelo = 0.6f;
    [SerializeField] private Transform visual;

    private bool recogida;
    private Vector3 posicionVisual;

    private void Awake()
    {
        GetComponent<SphereCollider>().isTrigger = true;
        Rigidbody cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        if (visual != null) posicionVisual = visual.localPosition;
    }

    private void Start() => Destroy(gameObject, Mathf.Max(1f, tiempoEnSuelo));

    public void ColocarEnSuelo(Vector3 origen)
    {
        Vector3 posicion = origen;
        float distancia = float.PositiveInfinity;
        foreach (RaycastHit impacto in Physics.RaycastAll(origen + Vector3.up * 2f,
                     Vector3.down, 30f, capasSuelo, QueryTriggerInteraction.Ignore))
        {
            // Ignorar cuerpos de enemigos/jugador y las paredes.
            if (impacto.rigidbody != null || impacto.normal.y < 0.6f ||
                impacto.collider.GetComponentInParent<VidaJugador>() != null ||
                impacto.collider.GetComponentInParent<VidaEnemigo>() != null ||
                impacto.distance >= distancia) continue;
            distancia = impacto.distance;
            posicion.y = impacto.point.y + alturaSobreSuelo;
        }
        transform.position = posicion;
    }

    private void Update()
    {
        if (visual == null) return;
        visual.Rotate(0f, 70f * Time.deltaTime, 0f, Space.Self);
        visual.localPosition = posicionVisual + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.1f);
    }

    private void OnTriggerEnter(Collider otro) => IntentarRecoger(otro);
    private void OnTriggerStay(Collider otro) => IntentarRecoger(otro);

    private void IntentarRecoger(Collider otro)
    {
        if (recogida || Time.timeScale <= 0f) return;
        VidaJugador jugador = otro.GetComponentInParent<VidaJugador>();
        // Si tiene toda la vida, el objeto permanece disponible.
        if (jugador == null || !jugador.Curar(cantidadCuracion)) return;
        recogida = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
