using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PuzzleSecuenciaLuces : MonoBehaviour
{
    
    [Header("Mejoras")]
    [SerializeField] private SeleccionBuffs seleccionBuffs;
    
    
    [Header("Pilares y aparicion")]
    [SerializeField] private LuzPuzzle prefabPilar;
    [SerializeField] private Transform[] puntosAparicion;
    [Range(1, 4)] [SerializeField] private int maximoPilares = 4;
    [Min(1.01f)] [SerializeField] private float factorVidaPorCiclo = 1.5f;
    [Header("Ondas de los pilares")]
    [SerializeField] private bool activarPulsos = true;
    [Min(1f)] [SerializeField] private float intervaloPulso = 8f;
    [Min(0.2f)] [SerializeField] private float avisoPulso = 1.2f;
    [Min(1f)] [SerializeField] private float alcancePulso = 25f;
    [Tooltip("Calcula el alcance hasta el extremo mas lejano de los colliders del mapa. Alcance Pulso queda como minimo.")]
    [SerializeField] private Transform limitesMapaPulso;
    [Min(0.1f)] [SerializeField] private float velocidadPulso = 10f;
    [Min(1)] [SerializeField] private int danioPulso = 20;
    [Min(0.1f)] [SerializeField] private float alturaPulso = 0.6f;
    private int ronda = 1;
    public int CicloActual => (ronda - 1) / Mathf.Clamp(maximoPilares, 1, 4) + 1;
    [Tooltip("Pilares antiguos. Sus posiciones sirven mientras configuras los puntos de aparicion.")]
    [SerializeField] private LuzPuzzle[] luces;

    [Header("Almas")]
    [Min(1)] [SerializeField] private int almasPorPilar = 3;
    [Min(0.1f)] [SerializeField] private float radioAbsorcion = 8f;

    [Header("Secuencia")]
    [SerializeField] private bool regenerarAlFallar;
    [SerializeField] private bool mostrarSecuenciaEnConsola = true;
    [SerializeField] private float duracionPistaEncendida = 0.55f;
    [SerializeField] private float duracionPistaApagada = 0.25f;
    [SerializeField] private float retrasoReinicio = 0.8f;

    [Header("Al resolver")]
    [SerializeField] private GameObject puertaOBarrera;
    [SerializeField] private UnityEvent alResolver;
    [SerializeField] private GeneradorEnemigos[] generadoresEnemigos;

    private static readonly List<PuzzleSecuenciaLuces> puzzlesActivos = new();
    private readonly List<LuzPuzzle> pilares = new();
    private readonly List<Pose> posiciones = new();
    private readonly List<int> cargas = new();
    private int[] secuenciaCorrecta;
    private int paso;
    private bool controladoPorZona;
    private bool intentoActivo;
    private bool ocupado;
    private bool resuelto;
    private bool cargados;
    private bool posicionesPreparadas;

    public bool AceptaEntrada => intentoActivo && cargados && !ocupado && !resuelto;
    public bool Resuelto => resuelto;
    public int EtapaActual => pilares.Count;
    public int MaximoPilares => maximoPilares;

    private void OnEnable() => puzzlesActivos.Add(this);

    private void Start()
    {
        if (!controladoPorZona) IniciarIntento();
    }

    public void ConfigurarZona(GeneradorEnemigos[] generadores)
    {
        controladoPorZona = true;
        generadoresEnemigos = generadores;
        PrepararPosiciones();
        OcultarPilaresAnteriores();
        if (puertaOBarrera != null) puertaOBarrera.SetActive(false);
    }

    private void PrepararPosiciones()
    {
        if (posicionesPreparadas) return;
        posiciones.Clear();
        var puntosUnicos = new HashSet<Transform>();
        if (puntosAparicion != null)
        {
            foreach (Transform punto in puntosAparicion)
                if (punto != null && puntosUnicos.Add(punto))
                    posiciones.Add(new Pose(punto.position, punto.rotation));
        }

        // Compatibilidad con los mapas anteriores, hasta asignar puntos propios.
        if (posiciones.Count == 0 && luces != null)
        {
            foreach (LuzPuzzle luz in luces)
                if (luz != null && puntosUnicos.Add(luz.transform))
                    posiciones.Add(new Pose(luz.transform.position, luz.transform.rotation));
        }
        posicionesPreparadas = true;
    }

    private void OcultarPilaresAnteriores()
    {
        if (luces == null) return;
        foreach (LuzPuzzle luz in luces)
            if (luz != null) luz.gameObject.SetActive(false);
    }

    public void IniciarIntento() { ronda = 1; PrepararRonda(1); }

    public void IniciarSiguienteRonda()
    {
        ronda++;
        PrepararRonda((ronda - 1) % Mathf.Clamp(maximoPilares, 1, 4) + 1);
    }

    private void PrepararRonda(int cantidad)
    {
        FinalizarIntento();
        maximoPilares = Mathf.Clamp(maximoPilares, 1, 4);
        if (generadoresEnemigos != null)
            foreach (var generador in generadoresEnemigos)
                if (generador != null) generador.MultiplicadorVida = Mathf.Pow(Mathf.Max(1.01f, factorVidaPorCiclo), CicloActual - 1);
        PrepararPosiciones();
        OcultarPilaresAnteriores();
        if (prefabPilar == null || posiciones.Count < Mathf.Max(1, maximoPilares))
        {
            Debug.LogError("Asigna un prefab Pilar y al menos Maximo Pilares puntos de aparicion diferentes.", this);
            return;
        }

        for (int i = 0; i < posiciones.Count; i++)
        {
            int otro = Random.Range(i, posiciones.Count);
            (posiciones[i], posiciones[otro]) = (posiciones[otro], posiciones[i]);
        }
        intentoActivo = true;
        for (int i = 0; i < cantidad; i++) AgregarPilar();
        StartCoroutine(CicloPulsos());
    }

    public void FinalizarIntento()
    {
        intentoActivo = false;
        StopAllCoroutines();
        ocupado = false;
        cargados = false;
        resuelto = false;
        paso = 0;
        secuenciaCorrecta = null;
        foreach (LuzPuzzle pilar in pilares)
        {
            if (pilar == null) continue;
            pilar.gameObject.SetActive(false);
            Destroy(pilar.gameObject);
        }
        pilares.Clear();
        cargas.Clear();
        if (puertaOBarrera != null) puertaOBarrera.SetActive(false);
    }

    private bool PuedeEmitirPulso() => intentoActivo && !resuelto && !ocupado &&
        (seleccionBuffs == null || !seleccionBuffs.Seleccionando);

    private float CalcularAlcancePulso(Vector3 origen)
    {
        float alcance = alcancePulso;
        if (limitesMapaPulso == null) return alcance;
        foreach (Collider suelo in limitesMapaPulso.GetComponentsInChildren<Collider>())
        {
            if (!suelo.enabled || suelo.isTrigger || suelo.attachedRigidbody != null) continue;
            Bounds bounds = suelo.bounds;
            float dx = Mathf.Max(Mathf.Abs(bounds.min.x - origen.x), Mathf.Abs(bounds.max.x - origen.x));
            float dz = Mathf.Max(Mathf.Abs(bounds.min.z - origen.z), Mathf.Abs(bounds.max.z - origen.z));
            alcance = Mathf.Max(alcance, Mathf.Sqrt(dx * dx + dz * dz) + 2f);
        }
        return alcance;
    }

    private IEnumerator CicloPulsos()
    {
        var jugador = FindFirstObjectByType<VidaJugador>();
        while (intentoActivo)
        {
            float tiempo = 0f;
            while (tiempo < Mathf.Max(1f, intervaloPulso))
            {
                if (PuedeEmitirPulso() && activarPulsos) tiempo += Time.deltaTime;
                yield return null;
            }
            if (PuedeEmitirPulso() && pilares.Count > 0 && jugador != null)
            {
                LuzPuzzle emisor = pilares[Random.Range(0, pilares.Count)];
                yield return emisor.EmitirPulso(jugador, avisoPulso, CalcularAlcancePulso(emisor.transform.position),
                    velocidadPulso, danioPulso, alturaPulso, PuedeEmitirPulso);
            }
        }
    }

    private void AgregarPilar()
    {
        Pose posicion = posiciones[pilares.Count];
        LuzPuzzle pilar = Instantiate(prefabPilar, posicion.position, posicion.rotation, transform);
        pilar.gameObject.SetActive(true);
        pilar.Configurar(this, pilares.Count);
        pilar.ConfigurarRango(radioAbsorcion);
        pilares.Add(pilar);
        cargas.Add(0);
        paso = 0;
        cargados = false;
        ocupado = false;
        for (int i = 0; i < pilares.Count; i++)
        {
            cargas[i] = 0;
            pilares[i].ReiniciarInteraccion();
            pilares[i].MostrarCarga(0f);
        }
        GenerarSecuencia();
    }

    // Una muerte entrega una sola alma al pilar pendiente mas cercano del mismo piso.
    public static void EntregarAlma(Vector3 posicion, GeneradorEnemigos origen)
    {
        PuzzleSecuenciaLuces receptor = null;
        int indice = -1;
        float distanciaMenor = float.PositiveInfinity;
        foreach (PuzzleSecuenciaLuces puzzle in puzzlesActivos)
        {
            if (!puzzle.intentoActivo || puzzle.resuelto || puzzle.ocupado || puzzle.cargados) continue;
            if (origen != null && puzzle.controladoPorZona &&
                System.Array.IndexOf(puzzle.generadoresEnemigos, origen) < 0) continue;
            for (int i = 0; i < puzzle.pilares.Count; i++)
            {
                if (puzzle.cargas[i] >= Mathf.Max(1, puzzle.almasPorPilar)) continue;
                float distancia = (puzzle.pilares[i].transform.position - posicion).sqrMagnitude;
                if (distancia > puzzle.radioAbsorcion * puzzle.radioAbsorcion || distancia >= distanciaMenor) continue;
                distanciaMenor = distancia;
                receptor = puzzle;
                indice = i;
            }
        }
        if (receptor != null) receptor.RecibirAlma(indice);
    }

    private void RecibirAlma(int indice)
    {
        // Evitamos sobrecargar más allá del máximo.
        cargas[indice] =
            Mathf.Min(
                cargas[indice] + 1,
                Mathf.Max(1, almasPorPilar)
            );


        // Actualizamos visualmente la carga.
        pilares[indice].MostrarCarga(
            (float)cargas[indice] /
            Mathf.Max(1, almasPorPilar)
        );


        // Comprobamos si TODOS los pilares
        // de esta ronda están completamente cargados.
        cargados =
            cargas.TrueForAll(
                carga =>
                    carga >=
                    Mathf.Max(
                        1,
                        almasPorPilar
                    )
            );


        if (cargados)
        {
            StartCoroutine(
                MostrarMejorasYContinuar()
            );
        }
    }

    private void GenerarSecuencia()
    {
        secuenciaCorrecta = new int[pilares.Count];
        for (int i = 0; i < secuenciaCorrecta.Length; i++) secuenciaCorrecta[i] = i;
        for (int i = 0; i < secuenciaCorrecta.Length; i++)
        {
            int otro = Random.Range(i, secuenciaCorrecta.Length);
            (secuenciaCorrecta[i], secuenciaCorrecta[otro]) = (secuenciaCorrecta[otro], secuenciaCorrecta[i]);
        }
        if (mostrarSecuenciaEnConsola)
            Debug.Log("Etapa " + pilares.Count + ". Orden de pilares (indices desde 0): " + string.Join(" - ", secuenciaCorrecta), this);
    }

    public void IntentarActivar(LuzPuzzle luz)
    {
        if (!AceptaEntrada || luz == null || !pilares.Contains(luz)) return;
        luz.MostrarSeleccionado();
        if (luz.Indice != secuenciaCorrecta[paso])
        {
            StartCoroutine(GestionarError());
            return;
        }
        paso++;
        if (paso == secuenciaCorrecta.Length) CompletarEtapa();
    }

    private IEnumerator ReproducirSecuencia()
    {
        ocupado = true;
        paso = 0;
        foreach (LuzPuzzle pilar in pilares) pilar.MostrarApagado();
        yield return new WaitForSeconds(0.4f);
        foreach (int indice in secuenciaCorrecta)
        {
            pilares[indice].MostrarPista();
            yield return new WaitForSeconds(duracionPistaEncendida);
            pilares[indice].MostrarApagado();
            yield return new WaitForSeconds(duracionPistaApagada);
        }
        foreach (LuzPuzzle pilar in pilares) pilar.MostrarReposo();
        ocupado = false;
    }

    private IEnumerator GestionarError()
    {
        ocupado = true;
        foreach (LuzPuzzle pilar in pilares) pilar.MostrarError();
        yield return new WaitForSeconds(retrasoReinicio);
        if (regenerarAlFallar) GenerarSecuencia();
        yield return ReproducirSecuencia();
    }

    private void CompletarEtapa()
    {
        ocupado = true;
        foreach (LuzPuzzle pilar in pilares) pilar.MostrarAcierto();
        resuelto = true;
        if (puertaOBarrera != null) puertaOBarrera.SetActive(true);
        if (generadoresEnemigos != null)
            foreach (GeneradorEnemigos generador in generadoresEnemigos)
                if (generador != null) generador.DetenerGeneracion();
        alResolver?.Invoke();
    }

    // Mantiene los enlaces de escenas antiguas. La carga ahora depende de almas.
    public void ActivarDesdePlaca() { }

    public void JugadorEntroEnZonaVision() => RepetirSecuencia();

    public void RepetirSecuencia()
    {
        if (AceptaEntrada) StartCoroutine(ReproducirSecuencia());
    }

    private void OnDisable()
    {
        puzzlesActivos.Remove(this);
        FinalizarIntento();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
        foreach (LuzPuzzle pilar in pilares)
            if (pilar != null) Gizmos.DrawWireSphere(pilar.transform.position, radioAbsorcion);
        if (puntosAparicion == null) return;
        foreach (Transform punto in puntosAparicion)
            if (punto != null) Gizmos.DrawWireSphere(punto.position, radioAbsorcion);
    }
    
    private IEnumerator MostrarMejorasYContinuar()
    {
        ocupado = true;


        // =====================================================
        // MOSTRAR CARTAS
        // =====================================================

        if (seleccionBuffs != null)
        {
            seleccionBuffs.MostrarSeleccionBuff();


            // Esperamos hasta que el jugador
            // haya seleccionado una mejora.
            yield return new WaitUntil(
                () => !seleccionBuffs.Seleccionando
            );
        }


        // =====================================================
        // CONTINUAR PUZZLE
        // =====================================================

        yield return ReproducirSecuencia();
    }
}
