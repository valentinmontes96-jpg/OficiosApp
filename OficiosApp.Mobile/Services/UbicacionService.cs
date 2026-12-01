namespace OficiosApp.Mobile.Services;

/// <summary>
/// Guarda la ciudad (zona) que el cliente eligió para buscar profesionales,
/// de modo que no tenga que elegirla cada vez que abre la app.
/// </summary>
public interface IUbicacionService
{
    int IdZonaSeleccionada { get; set; }
}

public class UbicacionService : IUbicacionService
{
    private const string Clave = "idZonaCliente";
    private int _idZona;
    private bool _cargado;

    public int IdZonaSeleccionada
    {
        get
        {
            if (!_cargado)
            {
                try { _idZona = Preferences.Default.Get(Clave, 0); }
                catch { /* Si el almacenamiento no está disponible, solo se usa memoria */ }
                _cargado = true;
            }
            return _idZona;
        }
        set
        {
            _idZona = value;
            _cargado = true;
            try { Preferences.Default.Set(Clave, value); }
            catch { /* Se mantiene solo en memoria */ }
        }
    }
}

