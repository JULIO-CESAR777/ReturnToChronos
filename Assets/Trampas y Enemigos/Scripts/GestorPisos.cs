using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GestorPisos : MonoBehaviour
{
    [SerializeField] private Transform jugador;
    [SerializeField] private ZonaPiso zona;
    [SerializeField] private Transform puntoReaparicion;
    [Min(0.05f)] [SerializeField] private float duracionFundido = 0.5f;

    public bool EnTransicion { get; private set; }
    public int RondaActual { get; private set; } = 1;
    public int MejorRonda { get; private set; }
    private VidaJugador vida;
    private ControladorJugador movimiento;
    private AtaqueJugador ataque;
    private PauseMenuManager pausa;
    private CanvasGroup fundido;
    private bool movimientoActivo;
    private bool ataqueActivo;
    private bool pausaActiva;

    private void Awake()
    {
        MejorRonda = PlayerPrefs.GetInt("Chronos.MejorRonda", 1);
        if (jugador == null || zona == null || puntoReaparicion == null ||
            !jugador.TryGetComponent(out vida))
        {
            Debug.LogError("Asigna jugador, zona y punto de reaparicion al gestor de rondas.", this);
            enabled = false;
            return;
        }
        movimiento = jugador.GetComponent<ControladorJugador>();
        ataque = jugador.GetComponent<AtaqueJugador>();
        pausa = FindFirstObjectByType<PauseMenuManager>();
        vida.Gestor = this;
        zona.Configurar(this);
    }

    private void Start() => zona.IniciarIntento();

    // Los triggers de entrada ya no cambian de mapa.
    public void Entrar(ZonaPiso entrada, Transform visitante) { }

    public void CompletarRonda()
    {
        if (!isActiveAndEnabled || EnTransicion || !zona.Resuelta) return;
        StartCoroutine(CambiarRonda(true));
    }

    public void Reaparecer()
    {
        if (!isActiveAndEnabled || EnTransicion) return;
        StartCoroutine(CambiarRonda(false));
    }

    private IEnumerator CambiarRonda(bool victoria)
    {
        EnTransicion = true;
        movimientoActivo = movimiento != null && movimiento.enabled;
        ataqueActivo = ataque != null && ataque.enabled;
        pausaActiva = pausa != null && pausa.enabled;
        if (movimiento != null) movimiento.enabled = false;
        if (ataque != null) ataque.enabled = false;
        if (pausa != null) pausa.enabled = false;
        CrearFundido();
        fundido.blocksRaycasts = true;
        yield return Fundir(0f, 1f);

        Vector3 posicionAnterior = jugador.position;
        Teletransportador.MoverJugador(jugador, puntoReaparicion);
        if (movimiento != null) movimiento.ReiniciarMovimiento();
        // Mantiene el encuadre al reaparecer, sin recorrer el mapa con la camara.
        if (Camera.main != null)
            Camera.main.transform.position += jugador.position - posicionAnterior;

        if (victoria)
        {
            RondaActual++;
            if (RondaActual > MejorRonda)
            {
                MejorRonda = RondaActual;
                PlayerPrefs.SetInt("Chronos.MejorRonda", MejorRonda);
                PlayerPrefs.Save();
            }
            zona.IniciarSiguienteRonda();
        }
        else
        {
            RondaActual = 1;
            vida.RestaurarTrasDerrota();
            zona.FinalizarIntento();
            zona.IniciarIntento();
        }

        yield return null;
        yield return Fundir(1f, 0f);
        RestaurarControles();
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(Screen.width - 240f, 16f, 230f, 50f),
            "Ronda " + RondaActual + "   |   Mejor ronda: " + MejorRonda);
    }

    private void CrearFundido()
    {
        if (fundido != null) return;
        var objeto = new GameObject("Fundido de ronda", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasGroup), typeof(GraphicRaycaster));
        objeto.transform.SetParent(transform, false);
        var canvas = objeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        fundido = objeto.GetComponent<CanvasGroup>();
        var fondo = new GameObject("Negro", typeof(RectTransform), typeof(Image));
        fondo.transform.SetParent(objeto.transform, false);
        fondo.GetComponent<Image>().color = Color.black;
        var rect = fondo.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        fundido.alpha = 0f;
    }

    private IEnumerator Fundir(float desde, float hasta)
    {
        float tiempo = 0f;
        while (tiempo < duracionFundido)
        {
            tiempo += Time.unscaledDeltaTime;
            fundido.alpha = Mathf.Lerp(desde, hasta, tiempo / duracionFundido);
            yield return null;
        }
        fundido.alpha = hasta;
    }

    private void RestaurarControles()
    {
        if (!EnTransicion) return;
        if (movimiento != null) movimiento.enabled = movimientoActivo;
        if (ataque != null) ataque.enabled = ataqueActivo;
        if (pausa != null) pausa.enabled = pausaActiva;
        if (fundido != null)
        {
            fundido.alpha = 0f;
            fundido.blocksRaycasts = false;
        }
        EnTransicion = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        RestaurarControles();
    }
}
