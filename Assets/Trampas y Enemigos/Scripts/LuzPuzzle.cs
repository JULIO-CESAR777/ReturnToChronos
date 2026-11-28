using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[RequireComponent(typeof(Collider))]
public class LuzPuzzle : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private Light luzObjetivo;
    [SerializeField] private Renderer renderizadorObjetivo;

    // Multiplicador URP
    [SerializeField] private float multiplicadorIntensidadLuz = 300f;

    [SerializeField] private Color colorApagado = new Color(0.12f, 0.12f, 0.14f);
    [SerializeField] private Color colorReposo = new Color(0.25f, 0.55f, 1f);
    [SerializeField] private Color colorPista = Color.white;
    [SerializeField] private Color colorSeleccionado = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color colorAcierto = new Color(0.2f, 1f, 0.35f);
    [SerializeField] private Color colorError = new Color(1f, 0.2f, 0.2f);

    [Header("Interaccion")]
    [SerializeField] private bool usarDistanciaAdicional = false;
    [SerializeField] private float rangoInteraccion = 2.5f;

    [Header("Feedback")]
    [SerializeField] private float duracionFeedbackCorrecto = 1f;

    [Header("Rango de almas")]
    [SerializeField] private Material materialRango;
    [Min(0.01f)] [SerializeField] private float grosorRango = 0.12f;
    [Tooltip("Separacion vertical respecto a la base del sprite, en unidades del mundo.")]
    [SerializeField] private float alturaRango = 0.08f;
    [SerializeField] private Color colorRangoVacio = new Color(0.25f, 0.65f, 1f, 0.65f);
    [SerializeField] private Color colorRangoLleno = new Color(0.2f, 1f, 0.45f, 0.9f);

    [Header("Visibilidad del pilar")]
    [SerializeField] private Color colorSinCarga = new Color(0.7f, 0.85f, 1f, 1f);
    [Min(0f)] [SerializeField] private float intensidadLuzGuia = 0.8f;

    private float radioRango;
    private Vector3 centroRangoAnterior;
    private LineRenderer circuloRango;
    private Material materialRangoInstancia;

    public void ConfigurarRango(float radio)
    {
        if (circuloRango == null)
        {
            if (materialRango == null)
            {
                Debug.LogWarning("Asigna Material Rango en el prefab del pilar para mostrar su alcance.", this);
                return;
            }
            var objeto = new GameObject("Rango de carga");
            objeto.transform.SetParent(transform, false);
            circuloRango = objeto.AddComponent<LineRenderer>();
            materialRangoInstancia = new Material(materialRango);
            // El borde utiliza color uniforme, sin estirar la textura de particulas.
            if (materialRangoInstancia.HasProperty("_BaseMap"))
                materialRangoInstancia.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (materialRangoInstancia.HasProperty("_MainTex"))
                materialRangoInstancia.SetTexture("_MainTex", Texture2D.whiteTexture);
            circuloRango.sharedMaterial = materialRangoInstancia;
            circuloRango.useWorldSpace = true;
            circuloRango.loop = true;
            circuloRango.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            circuloRango.receiveShadows = false;
            circuloRango.numCornerVertices = 2;
        }

        radioRango = radio;
        ActualizarRango(true);
        circuloRango.enabled = true;
    }

    private void ActualizarRango(bool forzar = false)
    {
        if (circuloRango == null) return;
        Vector3 centro = transform.position;
        if (renderizadorObjetivo != null) centro.y = renderizadorObjetivo.bounds.min.y;
        centro.y += alturaRango;
        circuloRango.widthMultiplier = grosorRango;
        if (!forzar && centro == centroRangoAnterior) return;
        centroRangoAnterior = centro;
        const int segmentos = 96;
        circuloRango.widthMultiplier = grosorRango;
        circuloRango.positionCount = segmentos;
        for (int i = 0; i < segmentos; i++)
        {
            float angulo = i * Mathf.PI * 2f / segmentos;
            circuloRango.SetPosition(i, centro + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * radioRango);
        }
    }

    private Coroutine feedbackSeleccionado;
    private Material materialObjetivo;
    private PuzzleSecuenciaLuces puzzle;
    private int indice;

    private int collidersDentroJugador = 0;
    private Transform jugador;

    public int Indice => indice;

    public void Configurar(PuzzleSecuenciaLuces duenio, int indiceLuz)
    {
        puzzle = duenio;
        indice = indiceLuz;

        if (luzObjetivo == null)
            luzObjetivo = GetComponentInChildren<Light>();

        if (renderizadorObjetivo == null)
            renderizadorObjetivo = GetComponentInChildren<Renderer>();

        if (renderizadorObjetivo != null && materialObjetivo == null)
            materialObjetivo = renderizadorObjetivo.material;

        MostrarApagado();
    }

    private void Update()
    {
        ActualizarRango();
        if (collidersDentroJugador <= 0 || puzzle == null)
            return;

        if (!puzzle.AceptaEntrada)
            return;

        if (!SePulsoInteractuar())
            return;

        if (usarDistanciaAdicional && jugador != null)
        {
            float distancia = Vector3.Distance(jugador.position, transform.position);
            if (distancia > rangoInteraccion)
                return;
        }

        ActivarLuz();
    }

    public void RecibirGolpe()
    {
        if (puzzle == null || !puzzle.AceptaEntrada)
            return;
        Debug.Log($"Luz {indice} recibió golpe, intentando activar en puzzle.");

        ActivarLuz();
    }
    private float ultimoTiempoActivado;
    private const float COOLDOWN_INTERACCION = 0.25f;
    private void ActivarLuz()
    {
        if (Time.time - ultimoTiempoActivado < COOLDOWN_INTERACCION)
            return;

        ultimoTiempoActivado = Time.time;

        if (puzzle != null)
            puzzle.IntentarActivar(this);
    }

    private void OnTriggerEnter(Collider otro)
    {
        // Verifica si la raíz del objeto tiene el Tag "Player"
        if (!otro.transform.root.CompareTag("Player"))
            return;

        collidersDentroJugador++;
        jugador = otro.transform.root;
    }

    private void OnTriggerExit(Collider otro)
    {
        if (!otro.transform.root.CompareTag("Player"))
            return;

        collidersDentroJugador--;

        if (collidersDentroJugador <= 0)
        {
            collidersDentroJugador = 0;
            jugador = null;
        }
    }

    public void ReiniciarInteraccion()
    {
        collidersDentroJugador = 0;
        jugador = null;
        ultimoTiempoActivado = float.NegativeInfinity;
        MostrarApagado();
    }

    public void MostrarCarga(float progreso)
    {
        if (circuloRango != null)
        {
            circuloRango.enabled = true;
            Color color = Color.Lerp(colorRangoVacio, colorRangoLleno, Mathf.Clamp01(progreso));
            circuloRango.startColor = circuloRango.endColor = color;
        }
        CancelarFeedback();
        AplicarVisual(Color.Lerp(colorSinCarga, colorReposo, Mathf.Clamp01(progreso)),
            Mathf.Lerp(intensidadLuzGuia, 1.2f, Mathf.Clamp01(progreso)));
    }

    private void OnDisable() => ReiniciarInteraccion();

    public void MostrarPista()
    {
        CancelarFeedback();
        AplicarVisual(colorPista, 3.5f);
    }

    public void MostrarReposo()
    {
        CancelarFeedback();
        AplicarVisual(colorReposo, 1.2f);
    }

    public void MostrarSeleccionado()
    {
        CancelarFeedback();
        feedbackSeleccionado = StartCoroutine(FeedbackCorrecto());
    }

    public void MostrarAcierto()
    {
        if (circuloRango != null) circuloRango.enabled = false;
        CancelarFeedback();
        AplicarVisual(colorAcierto, 5f);
    }

    public void MostrarError()
    {
        CancelarFeedback();
        AplicarVisual(colorError, 4f);
    }

    public void MostrarApagado()
    {
        CancelarFeedback();
        AplicarVisual(colorApagado, 0f);
    }

    private void CancelarFeedback()
    {
        if (feedbackSeleccionado == null)
            return;

        StopCoroutine(feedbackSeleccionado);
        feedbackSeleccionado = null;
    }

    private void AplicarVisual(Color color, float intensidad)
    {
        bool encendida = intensidad > 0.01f;

        if (luzObjetivo != null)
        {
            luzObjetivo.color = intensidad < intensidadLuzGuia ? colorSinCarga : color;
            luzObjetivo.intensity = Mathf.Max(intensidad, intensidadLuzGuia) * multiplicadorIntensidadLuz;
            luzObjetivo.enabled = luzObjetivo.intensity > 0f;
        }

        if (materialObjetivo != null)
        {
            materialObjetivo.color = color;

            if (materialObjetivo.HasProperty("_EmissionColor"))
            {
                if (encendida)
                {
                    materialObjetivo.EnableKeyword("_EMISSION");
                    materialObjetivo.SetColor("_EmissionColor", color * intensidad);
                }
                else
                {
                    materialObjetivo.SetColor("_EmissionColor", Color.black);
                }
            }
        }
    }

    private IEnumerator FeedbackCorrecto()
    {
        AplicarVisual(colorSeleccionado, 4f);
        yield return new WaitForSeconds(duracionFeedbackCorrecto);
        feedbackSeleccionado = null;
        AplicarVisual(colorReposo, 1.2f);
    }

    private static bool SePulsoInteractuar()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado != null && teclado.eKey.wasPressedThisFrame)
            return true;

        Gamepad mando = Gamepad.current;
        return mando != null && mando.buttonNorth.wasPressedThisFrame;
    }

    private void OnDestroy()
    {
        if (materialRangoInstancia != null) Destroy(materialRangoInstancia);
        CancelarFeedback();
        if (materialObjetivo != null)
        {
            Destroy(materialObjetivo);
            materialObjetivo = null;
        }
    }
}