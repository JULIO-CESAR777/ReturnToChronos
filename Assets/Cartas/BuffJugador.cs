using UnityEngine;

public class BuffJugador : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private ControladorJugador movimiento;
    [SerializeField] private AtaqueJugador ataque;
    [SerializeField] private VidaJugador vida;

    private void Awake()
    {
        if (movimiento == null)
            movimiento = GetComponent<ControladorJugador>();

        if (ataque == null)
            ataque = GetComponent<AtaqueJugador>();

        if (vida == null)
            vida = GetComponent<VidaJugador>();
    }

    public void AplicarCarta(CartaBuff carta)
    {
        if (carta == null)
            return;

        foreach (EfectoBuff efecto in carta.efectos)
        {
            AplicarEfecto(efecto);
        }

        Debug.Log(
            "Buff obtenido: " +
            carta.nombre
        );
    }

    private void AplicarEfecto(EfectoBuff efecto)
    {
        switch (efecto.tipo)
        {
            case TipoBuff.DanioPorcentaje:

                if (ataque != null)
                {
                    ataque.AumentarDanioPorcentaje(
                        efecto.valor
                    );
                }

                break;


            case TipoBuff.VelocidadAtaquePorcentaje:

                if (ataque != null)
                {
                    ataque.AumentarVelocidadAtaquePorcentaje(
                        efecto.valor
                    );
                }

                break;


            case TipoBuff.VelocidadMovimientoPorcentaje:

                if (movimiento != null)
                {
                    movimiento.AumentarVelocidadMovimientoPorcentaje(
                        efecto.valor
                    );
                }

                break;


            case TipoBuff.VidaMaxima:

                if (vida != null)
                {
                    vida.AumentarVidaMaxima(
                        Mathf.RoundToInt(
                            efecto.valor
                        )
                    );
                }

                break;
        }
    }
}