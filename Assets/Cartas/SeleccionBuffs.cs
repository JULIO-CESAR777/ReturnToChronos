using System.Collections.Generic;
using UnityEngine;

public class SeleccionBuffs : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject panelBuffs;

    [SerializeField] private CartaBuffUI[] cartasUI;


    [Header("Cartas disponibles")]
    [SerializeField] private CartaBuff[] poolCartas;


    [Header("Jugador")]
    [SerializeField] private BuffJugador jugador;


    [Header("Configuracion")]
    [SerializeField] private bool pausarJuegoMientrasElige = true;


    private bool seleccionando;
    
    public bool Seleccionando => seleccionando;


    // =========================================================
    // MOSTRAR
    // =========================================================

    public void MostrarSeleccionBuff()
    {
        if (seleccionando)
            return;

        if (poolCartas == null ||
            poolCartas.Length == 0)
        {
            Debug.LogWarning(
                "No hay cartas configuradas."
            );

            return;
        }

        seleccionando = true;


        if (panelBuffs != null)
        {
            panelBuffs.SetActive(true);
        }


        if (pausarJuegoMientrasElige)
        {
            Time.timeScale = 0f;
        }


        GenerarCartas();
    }


    // =========================================================
    // GENERAR TRES CARTAS RANDOM
    // =========================================================

    private void GenerarCartas()
    {
        List<CartaBuff> disponibles =
            new List<CartaBuff>();


        foreach (CartaBuff carta in poolCartas)
        {
            if (carta != null)
            {
                disponibles.Add(carta);
            }
        }


        for (int i = 0;
             i < cartasUI.Length;
             i++)
        {
            if (disponibles.Count == 0)
            {
                cartasUI[i].gameObject.SetActive(
                    false
                );

                continue;
            }


            int random =
                Random.Range(
                    0,
                    disponibles.Count
                );


            CartaBuff carta =
                disponibles[random];


            disponibles.RemoveAt(
                random
            );


            cartasUI[i].gameObject.SetActive(
                true
            );


            cartasUI[i].Configurar(
                carta,
                this
            );
        }
    }


    // =========================================================
    // ELEGIR
    // =========================================================

    public void ElegirCarta(
        CartaBuff carta
    )
    {
        if (!seleccionando)
            return;


        if (jugador != null)
        {
            jugador.AplicarCarta(
                carta
            );
        }


        seleccionando = false;


        if (panelBuffs != null)
        {
            panelBuffs.SetActive(false);
        }


        if (pausarJuegoMientrasElige)
        {
            Time.timeScale = 1f;
        }
    }
}