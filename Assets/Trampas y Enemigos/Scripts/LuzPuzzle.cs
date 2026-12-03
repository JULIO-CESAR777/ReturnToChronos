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
    [Tooltip("Separacion sobre el suelo detectado (o la base del sprite), en unidades del mundo.")]
    [SerializeField] private float alturaRango = 0.04f;
    [SerializeField] private Color colorRangoVacio = new Color(0.25f, 0.65f, 1f, 0.65f);
    [SerializeField] private Color colorRangoLleno = new Color(0.2f, 1f, 0.45f, 0.9f);

    [Header("Visibilidad del pilar")]
    [Tooltip("Color de la luz guia mientras el sprite permanece apagado.")]
    [SerializeField] private Color colorSinCarga = new Color(0.7f, 0.85f, 1f, 1f);
    [Min(0f)] [SerializeField] private float intensidadLuzGuia = 0.8f;

    [Min(1f)] [SerializeField] private float brilloPilar = 2f;
    [Min(0f)] [SerializeField] private float alturaLuzGuia = 5f;
    [Tooltip("Busca el suelo bajo el pilar; Altura Rango queda como separacion sobre ese suelo.")]
    [SerializeField] private bool ajustarRangoAlSuelo = true;
    [SerializeField] private LayerMask capasSuelo = ~0;

    private const int SegmentosRango = 96;
    private float radioRango;
    private Vector3 centroRango;
    private Vector3 posicionPilarAnterior;
    private float alturaSuelo;
    private float progresoCarga;
    private float progresoMostrado;
    private float pulsoCarga;
    private bool rangoVisible;
    private LineRenderer circuloRango;
    private LineRenderer resplandorRango;
    private LineRenderer arcoCarga;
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
            materialRangoInstancia = new Material(materialRango);
            if (materialRangoInstancia.HasProperty("_Cull")) materialRangoInstancia.SetFloat("_Cull", 0f);
            if (materialRangoInstancia.HasProperty("_BaseMap"))
                materialRangoInstancia.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (materialRangoInstancia.HasProperty("_MainTex"))
                materialRangoInstancia.SetTexture("_MainTex", Texture2D.whiteTexture);
            circuloRango = CrearLineaRango("Limite de absorcion", true);
            resplandorRango = CrearLineaRango("Resplandor del rango", true);
            arcoCarga = CrearLineaRango("Progreso de almas", false);
        }
        radioRango = Mathf.Max(0.01f, radio);
        rangoVisible = true;
        ActualizarRango(true);
    }

    private LineRenderer CrearLineaRango(string nombre, bool cerrado)
    {
        var objeto = new GameObject(nombre);
        objeto.transform.SetParent(transform, false);
        var linea = objeto.AddComponent<LineRenderer>();
        linea.sharedMaterial = materialRangoInstancia;
        linea.useWorldSpace = true;
        linea.loop = cerrado;
        // La cinta queda horizontal, sin girarse hacia la camara.
        linea.alignment = LineAlignment.TransformZ;
        linea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        linea.receiveShadows = false;
        linea.numCornerVertices = 2;
        linea.numCapVertices = 4;
        return linea;
    }

    private void BuscarSuelo()
    {
        alturaSuelo = renderizadorObjetivo != null ? renderizadorObjetivo.bounds.min.y : transform.position.y;
        if (!ajustarRangoAlSuelo) return;
        float distancia = float.PositiveInfinity;
        foreach (RaycastHit impacto in Physics.RaycastAll(transform.position + Vector3.up * 2f,
                     Vector3.down, 40f, capasSuelo, QueryTriggerInteraction.Ignore))
        {
            if (impacto.collider.transform.IsChildOf(transform) || impacto.rigidbody != null ||
                impacto.normal.y < 0.6f || impacto.distance >= distancia ||
                impacto.collider.GetComponentInParent<VidaJugador>() != null ||
                impacto.collider.GetComponentInParent<VidaEnemigo>() != null) continue;
            alturaSuelo = impacto.point.y;
            distancia = impacto.distance;
        }
    }

    private void LateUpdate() => ActualizarRango();

    private void ActualizarRango(bool forzar = false)
    {
        if (circuloRango == null) return;
        bool mover = forzar || transform.position != posicionPilarAnterior;
        if (mover)
        {
            BuscarSuelo();
            posicionPilarAnterior = transform.position;
        }
        Vector3 centro = new Vector3(transform.position.x, alturaSuelo + alturaRango, transform.position.z);
        if (mover || centro != centroRango)
        {
            centroRango = centro;
            DibujarArco(circuloRango, radioRango, 1f, centro);
            DibujarArco(resplandorRango, radioRango, 1f, centro - Vector3.up * 0.005f);
        }
        // El billboard del sprite no debe inclinar las lineas ni mover la luz guia.
        Quaternion horizontal = Quaternion.Euler(90f, 0f, 0f);
        circuloRango.transform.rotation = horizontal;
        resplandorRango.transform.rotation = horizontal;
        arcoCarga.transform.rotation = horizontal;
        if (luzObjetivo != null)
        {
            luzObjetivo.transform.position = centro + Vector3.up * alturaLuzGuia;
            luzObjetivo.transform.rotation = horizontal;
        }

        pulsoCarga = Mathf.MoveTowards(pulsoCarga, 0f, Time.deltaTime * 2f);
        progresoMostrado = Mathf.MoveTowards(progresoMostrado, progresoCarga, Time.deltaTime * 2f);
        Color color = Color.Lerp(colorRangoVacio, colorRangoLleno, progresoMostrado);
        circuloRango.startColor = circuloRango.endColor = color;
        circuloRango.widthMultiplier = grosorRango * (1f + pulsoCarga * 0.6f);
        color.a *= 0.18f + pulsoCarga * 0.15f;
        resplandorRango.startColor = resplandorRango.endColor = color;
        resplandorRango.widthMultiplier = grosorRango * (4f + pulsoCarga * 2f);
        arcoCarga.startColor = arcoCarga.endColor = colorRangoLleno;
        arcoCarga.widthMultiplier = grosorRango * 1.5f;
        DibujarArco(arcoCarga, Mathf.Max(0.01f, radioRango - grosorRango * 3f),
            progresoMostrado, centro + Vector3.up * 0.005f);
        circuloRango.enabled = resplandorRango.enabled = rangoVisible;
        arcoCarga.enabled = rangoVisible && progresoMostrado > 0f;
    }

    private static void DibujarArco(LineRenderer linea, float radio, float progreso, Vector3 centro)
    {
        int segmentos = Mathf.Max(1, Mathf.CeilToInt(SegmentosRango * progreso));
        linea.positionCount = linea.loop ? segmentos : segmentos + 1;
        for (int i = 0; i < linea.positionCount; i++)
        {
            float angulo = i * Mathf.PI * 2f * progreso / segmentos - Mathf.PI * 0.5f;
            linea.SetPosition(i, centro + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * radio);
        }
    }

    public IEnumerator EmitirPulso(VidaJugador jugador, float aviso, float alcance,
        float velocidad, int danio, float altura, System.Func<bool> puedeContinuar)
    {
        if (materialRangoInstancia == null) yield break;
        var onda = CrearLineaRango("Onda peligrosa", true);
        Vector3 centro = centroRango;
        float tiempo = 0f;
        bool golpeado = false;
        var cuerpo = jugador.GetComponent<CharacterController>();
        var colision = jugador.GetComponent<Collider>();
        float distanciaAnterior = Vector2.Distance(new Vector2(jugador.transform.position.x, jugador.transform.position.z),
            new Vector2(centro.x, centro.z));
        while (tiempo < aviso && puedeContinuar())
        {
            onda.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            onda.widthMultiplier = 0.15f + 0.15f * Mathf.Abs(Mathf.Sin(tiempo * 12f));
            onda.startColor = onda.endColor = new Color(1f, 0.55f, 0.05f, 1f);
            DibujarArco(onda, 1.5f, 1f, centro);
            tiempo += Time.deltaTime;
            yield return null;
        }
        distanciaAnterior = Vector2.Distance(new Vector2(jugador.transform.position.x, jugador.transform.position.z),
            new Vector2(centro.x, centro.z));
        float radio = 0f;
        while (radio < alcance && puedeContinuar())
        {
            if (Time.deltaTime <= 0f) { yield return null; continue; }
            float anterior = radio;
            radio = Mathf.Min(alcance, radio + Mathf.Max(0.1f, velocidad) * Time.deltaTime);
            onda.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            onda.widthMultiplier = 0.35f;
            onda.startColor = onda.endColor = new Color(1f, 0.15f, 0.03f, 1f);
            DibujarArco(onda, radio, 1f, centro);
            Vector3 posicion = jugador.transform.position;
            float distancia = Vector2.Distance(new Vector2(posicion.x, posicion.z), new Vector2(centro.x, centro.z));
            float margen = cuerpo != null ? cuerpo.radius * Mathf.Max(jugador.transform.lossyScale.x, jugador.transform.lossyScale.z) : 0.4f;
            bool cruza = Mathf.Min(distanciaAnterior - anterior, distancia - radio) <= margen + 0.2f &&
                         Mathf.Max(distanciaAnterior - anterior, distancia - radio) >= -margen - 0.2f;
            float pies = colision != null ? colision.bounds.min.y : posicion.y;
            if (!golpeado && cruza && pies <= centro.y + altura &&
                (colision == null || colision.bounds.max.y >= centro.y))
            {
                golpeado = true;
                jugador.RecibirDanio(danio, centro);
            }
            distanciaAnterior = distancia;
            yield return null;
        }
        if (onda != null) Destroy(onda.gameObject);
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
        progreso = Mathf.Clamp01(progreso);
        if (progreso > progresoCarga) pulsoCarga = 1f;
        progresoCarga = progreso;
        if (progreso <= 0f) progresoMostrado = 0f;
        rangoVisible = true;
        CancelarFeedback();
        // El halo muestra el avance; el sprite se ilumina al completar la carga.
        AplicarVisual(progreso >= 1f ? colorReposo : colorApagado,
            progreso >= 1f ? 1.2f : 0f);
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
        rangoVisible = false;
        if (circuloRango != null) circuloRango.enabled = false;
        if (resplandorRango != null) resplandorRango.enabled = false;
        if (arcoCarga != null) arcoCarga.enabled = false;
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
            // Sprite-Unlit no recibe luces 3D: darle brillo propio preservando su transparencia.
            Color tinte = color * (encendida ? brilloPilar : 1f);
            tinte.a = color.a;
            materialObjetivo.color = tinte;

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