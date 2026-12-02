using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ZonaPiso : MonoBehaviour
{
    [SerializeField] private PuzzleSecuenciaLuces puzzle;
    [SerializeField] private GeneradorEnemigos[] generadores = new GeneradorEnemigos[0];
    private GestorPisos gestor;
    public bool Resuelta => puzzle != null && puzzle.Resuelto;

    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    public void Configurar(GestorPisos coordinador)
    {
        gestor = coordinador;
        if (puzzle != null) puzzle.ConfigurarZona(generadores);
        foreach (var generador in generadores)
        {
            if (generador == null) continue;
            generador.ControladoPorZona = true;
            generador.FinalizarIntento();
        }
    }

    private void OnTriggerEnter(Collider otro)
    {
        VidaJugador jugador = otro.GetComponentInParent<VidaJugador>();
        if (jugador != null) RegistrarLlegada(jugador.transform);
    }

    public void RegistrarLlegada(Transform jugador)
    {
        if (gestor != null) gestor.Entrar(this, jugador);
    }

    public void IniciarIntento()
    {
        if (puzzle != null) puzzle.IniciarIntento();
        foreach (var generador in generadores)
            if (generador != null) generador.IniciarIntento();
    }

    public void IniciarSiguienteRonda()
    {
        foreach (var generador in generadores)
            if (generador != null) generador.FinalizarIntento();
        if (puzzle != null) puzzle.IniciarSiguienteRonda();
        foreach (var generador in generadores)
            if (generador != null) generador.IniciarIntento();
    }

    public void FinalizarIntento()
    {
        if (puzzle != null) puzzle.FinalizarIntento();
        foreach (var generador in generadores)
            if (generador != null) generador.FinalizarIntento();
    }
}
