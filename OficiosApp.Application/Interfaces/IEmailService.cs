namespace OficiosApp.Application.Interfaces;

public interface IEmailService
{
    Task<bool> EnviarCodigoRecuperacionAsync(string emailDestino, string nombreUsuario, string codigo);
}

