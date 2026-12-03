using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CartaBuffUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [Header("UI")]
    [SerializeField] private TMP_Text textoNombre;
    [SerializeField] private TMP_Text textoDescripcion;
    [SerializeField] private Image icono;
    [SerializeField] private Button boton;

    [Header("Estilo")]
    [SerializeField] private TMP_FontAsset fuenteTitulo;
    private Image acentoSuperior;
    private TMP_Text categoria;
    private TMP_Text simbolo;
    private Vector3 escalaBase;
    private bool apuntada;
    private bool seleccionada;

    private CartaBuff cartaActual;
    private SeleccionBuffs gestor;


    private void Awake()
    {
        escalaBase = transform.localScale;
        CrearEstilo();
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
        ActualizarEstilo(carta);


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


    private void CrearEstilo()
    {
        var fondo = GetComponent<Image>();
        if (fondo != null) fondo.color = new Color(0.09f, 0.065f, 0.08f, 0.98f);
        if (boton != null)
        {
            var colores = boton.colors;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(1.35f, 1.2f, 1.1f);
            colores.selectedColor = colores.highlightedColor;
            colores.pressedColor = new Color(0.8f, 0.7f, 0.65f);
            colores.fadeDuration = 0.12f;
            boton.colors = colores;
        }
        Color oro = new Color(0.65f, 0.43f, 0.22f);
        Banda("Borde izquierdo", new Vector2(0.025f, 0.025f), new Vector2(0.03f, 0.975f), oro);
        Banda("Borde derecho", new Vector2(0.97f, 0.025f), new Vector2(0.975f, 0.975f), oro);
        acentoSuperior = Banda("Acento superior", new Vector2(0.025f, 0.97f), new Vector2(0.975f, 0.978f), oro);
        Banda("Borde inferior", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.03f), oro);
        Banda("Separador", new Vector2(0.16f, 0.46f), new Vector2(0.84f, 0.463f), oro);
        Banda("Fondo elegir", new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.14f), new Color(0.23f, 0.13f, 0.1f));
        categoria = Etiqueta("Categoria", new Vector2(0.1f, 0.86f), new Vector2(0.9f, 0.93f), 16f);
        var elegir = Etiqueta("Elegir", new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.14f), 18f);
        elegir.text = "ELEGIR MEJORA";
        elegir.color = new Color(1f, 0.82f, 0.53f);
        simbolo = Etiqueta("Sello", new Vector2(0.3f, 0.64f), new Vector2(0.7f, 0.83f), 60f);
        AjustarTexto(textoNombre, new Vector2(0.1f, 0.48f), new Vector2(0.9f, 0.62f), 30f);
        AjustarTexto(textoDescripcion, new Vector2(0.12f, 0.19f), new Vector2(0.88f, 0.42f), 22f);
        if (textoNombre != null)
        {
            if (fuenteTitulo != null) textoNombre.font = fuenteTitulo;
            textoNombre.color = new Color(1f, 0.88f, 0.68f);
        }
        if (textoDescripcion != null) textoDescripcion.color = new Color(0.85f, 0.81f, 0.77f);
        if (icono != null)
        {
            Colocar(icono.rectTransform, new Vector2(0.3f, 0.64f), new Vector2(0.7f, 0.83f));
            icono.preserveAspect = true;
            icono.raycastTarget = false;
        }
    }

    private void ActualizarEstilo(CartaBuff carta)
    {
        TipoBuff tipo = carta.efectos != null && carta.efectos.Length > 0 ? carta.efectos[0].tipo : TipoBuff.DanioPorcentaje;
        Color color = tipo == TipoBuff.VidaMaxima ? new Color(0.5f, 0.85f, 0.65f) :
            tipo == TipoBuff.VelocidadMovimientoPorcentaje ? new Color(0.5f, 0.78f, 1f) : new Color(1f, 0.45f, 0.22f);
        acentoSuperior.color = categoria.color = simbolo.color = color;
        categoria.text = tipo == TipoBuff.VidaMaxima ? "VITALIDAD" :
            tipo == TipoBuff.VelocidadMovimientoPorcentaje ? "CELERIDAD" : "PODER";
        simbolo.text = string.IsNullOrEmpty(carta.nombre) ? "+" : carta.nombre.Substring(0, 1).ToUpperInvariant();
        simbolo.gameObject.SetActive(carta.icono == null);
    }

    private Image Banda(string nombre, Vector2 min, Vector2 max, Color color)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        objeto.transform.SetParent(transform, false);
        var imagen = objeto.GetComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        Colocar(imagen.rectTransform, min, max);
        return imagen;
    }

    private TMP_Text Etiqueta(string nombre, Vector2 min, Vector2 max, float tamano)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.transform.SetParent(transform, false);
        var texto = objeto.GetComponent<TextMeshProUGUI>();
        texto.font = fuenteTitulo != null ? fuenteTitulo : textoNombre.font;
        AjustarTexto(texto, min, max, tamano);
        return texto;
    }

    private static void Colocar(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void AjustarTexto(TMP_Text texto, Vector2 min, Vector2 max, float tamano)
    {
        if (texto == null) return;
        Colocar(texto.rectTransform, min, max);
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = tamano;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamano * 0.65f;
        texto.fontSizeMax = tamano;
        texto.raycastTarget = false;
    }

    private void Update() => transform.localScale = Vector3.Lerp(transform.localScale,
        escalaBase * (apuntada || seleccionada ? 1.035f : 1f), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
    private void OnDisable() { apuntada = seleccionada = false; transform.localScale = escalaBase; }
    public void OnPointerEnter(PointerEventData datos) => apuntada = true;
    public void OnPointerExit(PointerEventData datos) => apuntada = false;
    public void OnSelect(BaseEventData datos) => seleccionada = true;
    public void OnDeselect(BaseEventData datos) => seleccionada = false;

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