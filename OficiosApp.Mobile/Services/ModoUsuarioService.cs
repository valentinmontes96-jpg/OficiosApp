namespace OficiosApp.Mobile.Services;

/// <summary>
/// Permite a un usuario con rol Profesional alternar entre su Panel Profesional
/// (ofrecer servicios) y el Modo Cliente (buscar y contratar a otros profesionales).
/// </summary>
public interface IModoUsuarioService
{
    bool ViendoComoCliente { get; }
    event Action? OnCambioModo;
    void ActivarModoCliente();
    void ActivarModoProfesional();
}

public class ModoUsuarioService : IModoUsuarioService
{
    public bool ViendoComoCliente { get; private set; }

    public event Action? OnCambioModo;

    public void ActivarModoCliente()
    {
        if (!ViendoComoCliente)
        {
            ViendoComoCliente = true;
            OnCambioModo?.Invoke();
        }
    }

    public void ActivarModoProfesional()
    {
        if (ViendoComoCliente)
        {
            ViendoComoCliente = false;
            OnCambioModo?.Invoke();
        }
    }
}

