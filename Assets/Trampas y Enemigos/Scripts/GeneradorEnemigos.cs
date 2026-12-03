using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Instancia enemigos en puntos de aparicion, con limite y cadencia.
/// El puzzle puede detener la generacion al resolverse.
/// </summary>
public class GeneradorEnemigos : MonoBehaviour
{
    [SerializeField] GameObject prefabEnemigo;
    [SerializeField] Transform[] puntosAparicion;
    [SerializeField] Transform jugador;
    [SerializeField] float intervaloAparicion = 3f;
    [SerializeField] bool aparecerAlIniciar = true;
    [SerializeField] bool generarActivo = true;
    [Tooltip("Si el puzzle llama a DetenerGeneracion, tambien elimina a los enemigos que ya estan en escena.")]
    [SerializeField] bool eliminarVivosAlDetener;

    GameObject contenedorRecogibles;
    public float MultiplicadorVida { get; set; } = 1f;
    float temporizador;
    readonly List<GameObject> enemigosVivos = new List<GameObject>();

    public bool GenerarActivo => generarActivo;
    public int CantidadVivos => enemigosVivos.Count;

    public bool ControladoPorZona { get; set; }

    void Awake()
    {
        if (jugador == null)
        {
            GameObject encontrado = GameObject.FindGameObjectWithTag("Player");
            if (encontrado != null)
                jugador = encontrado.transform;
        }

    }

    void Start()
    {
        if (!ControladoPorZona && aparecerAlIniciar && generarActivo)
            GenerarUno();
    }

    void Update()
    {
        if (!generarActivo)
            return;

        if (prefabEnemigo == null || puntosAparicion == null || puntosAparicion.Length == 0)
            return;

       // LimpiarLista();
       // if (enemigosVivos.Count >= maximoVivos)
          //  return;

        temporizador += Time.deltaTime;
        if (temporizador < intervaloAparicion)
            return;

        temporizador = 0f;
        GenerarUno();
    }

    public void GenerarUno()
    {
        if (!generarActivo)
            return;

        if (prefabEnemigo == null || puntosAparicion == null || puntosAparicion.Length == 0)
            return;

        //LimpiarLista();
       // if (enemigosVivos.Count >= maximoVivos)
          //  return;

        Transform punto = puntosAparicion[Random.Range(0, puntosAparicion.Length)];
        if (punto == null)
            return;

        GameObject enemigo = Instantiate(prefabEnemigo, punto.position, punto.rotation);
        enemigosVivos.Add(enemigo);
        var vida = enemigo.GetComponent<VidaEnemigo>();
        if (vida != null) vida.EscalarVida(MultiplicadorVida);

        EnemigoSeguirJugador seguimiento = enemigo.GetComponent<EnemigoSeguirJugador>();
        if (seguimiento != null && jugador != null)
            seguimiento.AsignarJugador(jugador);

        RastreadorEnemigoGenerado rastreador = enemigo.GetComponent<RastreadorEnemigoGenerado>();
        if (rastreador == null)
            rastreador = enemigo.AddComponent<RastreadorEnemigoGenerado>();
        rastreador.Vincular(this);
    }

    public void DetenerGeneracion()
    {
        generarActivo = false;
        temporizador = 0f;

        if (!eliminarVivosAlDetener)
            return;

        RetirarEnemigos();
    }

    public void RegistrarRecogible(VidaRecogible recogible)
    {
        if (recogible == null) return;
        if (contenedorRecogibles == null)
        {
            contenedorRecogibles = new GameObject("Vida de la ronda");
            contenedorRecogibles.transform.SetParent(transform, false);
        }
        recogible.transform.SetParent(contenedorRecogibles.transform, true);
    }

    public void FinalizarIntento()
    {
        generarActivo = false;
        temporizador = 0f;
        RetirarEnemigos();
        if (contenedorRecogibles != null)
        {
            contenedorRecogibles.SetActive(false);
            Destroy(contenedorRecogibles);
            contenedorRecogibles = null;
        }
    }

    public void IniciarIntento()
    {
        ReanudarGeneracion();
        if (aparecerAlIniciar) GenerarUno();
    }

    private void RetirarEnemigos()
    {
        for (int i = enemigosVivos.Count - 1; i >= 0; i--)
        {
            if (enemigosVivos[i] != null)
            {
                enemigosVivos[i].SetActive(false);
                Destroy(enemigosVivos[i]);
            }
        }

        enemigosVivos.Clear();
    }

    public void ReanudarGeneracion()
    {
        generarActivo = true;
    }

    public void AvisarEnemigoDestruido(GameObject enemigo)
    {
        enemigosVivos.Remove(enemigo);
    }

    void LimpiarLista()
    {
        enemigosVivos.RemoveAll(enemigo => enemigo == null);
    }
}

public class RastreadorEnemigoGenerado : MonoBehaviour
{
    GeneradorEnemigos duenio;
    public GeneradorEnemigos Duenio => duenio;

    public void Vincular(GeneradorEnemigos generador)
    {
        duenio = generador;
    }

    void OnDestroy()
    {
        if (duenio != null)
            duenio.AvisarEnemigoDestruido(gameObject);
    }
}
