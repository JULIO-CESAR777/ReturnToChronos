
using UnityEngine;
using System.Collections;

public class VidaEnemigo : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private int vidaMaxima = 100;

    [Header("Drop de vida")]
    [Range(0f, 100f)] [SerializeField] private float probabilidadDropVida = 20f;
    [SerializeField] private VidaRecogible prefabVida;

    [Header("Efectos de muerte")]
    [SerializeField] private ParticleSystem particulasMuerte;
    [SerializeField] private Transform puntoParticulas;

    [Header("Duracion de particulas")]
    [SerializeField] private float tiempoEmision = 0.5f;
    [SerializeField] private float tiempoMaximoEfecto = 5f;

    public bool EstaMuerto => estaMuerto;
    private SpriteRenderer sprite;
    private Coroutine destello;
    private Color colorReposo;

    private int vidaActual;
    private bool estaMuerto = false;

    public void EscalarVida(float multiplicador)
    {
        // Limite numerico para evitar desbordar int en partidas muy largas.
        double escalada = (double)vidaMaxima * Mathf.Max(1f, multiplicador);
        vidaActual = vidaMaxima = (int)System.Math.Min(int.MaxValue, System.Math.Ceiling(escalada));
    }

    private void Awake()
    {
        vidaActual = vidaMaxima;
        sprite = GetComponentInChildren<SpriteRenderer>();
    }

    public void RecibirDaño(int cantidad)
    {
        if (estaMuerto || cantidad <= 0)
            return;

        vidaActual = Mathf.Max(0, vidaActual - cantidad);

        Debug.Log(
            gameObject.name +
            " recibió " +
            cantidad +
            " de daño. Vida restante: " +
            vidaActual
        );

        if (vidaActual <= 0)
        {
            Morir();
        }
        else if (sprite != null)
        {
            if (destello != null) StopCoroutine(destello);
            else colorReposo = sprite.color;
            destello = StartCoroutine(MostrarImpacto());
        }
    }

    private IEnumerator MostrarImpacto()
    {
        sprite.color = new Color(1f, 0.64f, 0.34f, colorReposo.a);
        yield return new WaitForSeconds(0.08f);
        sprite.color = colorReposo;
        destello = null;
    }

    private void OnDisable()
    {
        if (destello == null) return;
        StopCoroutine(destello);
        sprite.color = colorReposo;
        destello = null;
    }

    private void SoltarVida(GeneradorEnemigos generador)
    {
        float probabilidad = Mathf.Clamp(probabilidadDropVida, 0f, 100f);
        if (prefabVida == null || probabilidad <= 0f ||
            (probabilidad < 100f && Random.value >= probabilidad / 100f)) return;

        VidaRecogible vida = Instantiate(prefabVida, transform.position, Quaternion.identity);
        vida.ColocarEnSuelo(transform.position);
        if (generador != null) generador.RegistrarRecogible(vida);
    }

    private void Morir()
    {
        if (estaMuerto)
            return;

        estaMuerto = true;
        var rastreador = GetComponent<RastreadorEnemigoGenerado>();
        SoltarVida(rastreador != null ? rastreador.Duenio : null);
        PuzzleSecuenciaLuces.EntregarAlma(transform.position, rastreador != null ? rastreador.Duenio : null);

        Debug.Log(gameObject.name + " murió.");

        if (particulasMuerte != null)
        {
            Vector3 posicion = puntoParticulas != null
                ? puntoParticulas.position
                : transform.position;

            ParticleSystem efecto = Instantiate(
                particulasMuerte,
                posicion,
                Quaternion.identity
            );

            efecto.gameObject.SetActive(true);
            ParticleSystem[] sistemas =
                efecto.GetComponentsInChildren<ParticleSystem>(true);

            foreach (ParticleSystem sistema in sistemas)
            {
                var main = sistema.main;
                main.loop = false;
                main.stopAction = ParticleSystemStopAction.None;
            }

            efecto.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            efecto.Play(true);
            ControladorParticulasMuerte controlador =
                efecto.gameObject.AddComponent<ControladorParticulasMuerte>();

            controlador.Inicializar(
                tiempoEmision,
                tiempoMaximoEfecto
            );
        }

        Destroy(gameObject);
    }
}

public class ControladorParticulasMuerte : MonoBehaviour
{
    private float tiempoEmision;
    private float tiempoMaximo;

    private ParticleSystem[] sistemas;

    public void Inicializar(float emision, float maximo)
    {
        tiempoEmision = Mathf.Max(0f, emision);
        tiempoMaximo = Mathf.Max(0.1f, maximo);

        sistemas = GetComponentsInChildren<ParticleSystem>(true);

        StartCoroutine(ControlarEfecto());
    }

    private IEnumerator ControlarEfecto()
    {
        // Permitir que se reproduzca el efecto
        yield return new WaitForSeconds(tiempoEmision);
        foreach (ParticleSystem sistema in sistemas)
        {
            if (sistema != null)
            {
                sistema.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmitting
                );
            }
        }

        // Esperar a que desaparezcan naturalmente
        float tiempoRestante = Mathf.Max(
            0f,
            tiempoMaximo - tiempoEmision
        );

        float transcurrido = 0f;

        while (transcurrido < tiempoRestante)
        {
            bool hayParticulas = false;

            foreach (ParticleSystem sistema in sistemas)
            {
                if (sistema != null && sistema.IsAlive(true))
                {
                    hayParticulas = true;
                    break;
                }
            }

            if (!hayParticulas)
                break;

            transcurrido += Time.deltaTime;
            yield return null;
        }

        // Destruccion garantizada
        Destroy(gameObject);
    }
}
