using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CartaBuffUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text textoNombre;
    [SerializeField] private TMP_Text textoDescripcion;
    [SerializeField] private Image icono;
    [SerializeField] private Button boton;

    private CartaBuff cartaActual;
    private SeleccionBuffs gestor;


    private void Awake()
    {
        if (boton != null)
        {
            boton.onClick.AddListener(
                Elegir
            );
        }
    }


    public void Configurar(
        CartaBuff carta,
        SeleccionBuffs seleccion
    )
    {
        cartaActual = carta;

        gestor = seleccion;


        if (textoNombre != null)
        {
            textoNombre.text =
                carta.nombre;
        }


        if (textoDescripcion != null)
        {
            textoDescripcion.text =
                carta.descripcion;
        }


        if (icono != null)
        {
            icono.sprite =
                carta.icono;

            icono.enabled =
                carta.icono != null;
        }
    }


    private void Elegir()
    {
        if (cartaActual == null ||
            gestor == null)
        {
            return;
        }

        gestor.ElegirCarta(
            cartaActual
        );
    }
}