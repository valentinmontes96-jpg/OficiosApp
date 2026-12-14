namespace OficiosApp.Mobile.Services;

/// <summary>
/// Permite a un usuario con rol Profesional alternar entre su Panel Profesional
/// (ofrecer servicios) y el Modo Cliente (buscar y contratar a otros profesionales),
/// además de mantener sincronizada su foto de perfil en el menú inferior.
/// </summary>
public interface IModoUsuarioService
{
    bool ViendoComoCliente { get; }
    string? FotoPerfilActual { get; }
    event Action? OnCambioModo;
    void ActivarModoCliente();
    void ActivarModoProfesional();
    void ActualizarFotoPerfil(string? url);
    void LimpiarSesion();
}

public class ModoUsuarioService : IModoUsuarioService
{
    public bool ViendoComoCliente { get; private set; }
    public string? FotoPerfilActual { get; private set; }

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

    public void ActualizarFotoPerfil(string? url)
    {
        if (!string.Equals(FotoPerfilActual, url, StringComparison.Ordinal))
        {
            FotoPerfilActual = url;
            OnCambioModo?.Invoke();
        }
    }

    public void LimpiarSesion()
    {
        ViendoComoCliente = false;
        FotoPerfilActual = null;
        OnCambioModo?.Invoke();
    }
}
