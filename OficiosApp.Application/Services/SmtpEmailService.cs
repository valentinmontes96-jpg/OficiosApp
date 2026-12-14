using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OficiosApp.Application.Interfaces;

namespace OficiosApp.Application.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> EnviarCodigoRecuperacionAsync(string emailDestino, string nombreUsuario, string codigo)
    {
        var smtpHost = _configuration["Email:SmtpHost"] ?? "smtp.gmail.com";
        var smtpPort = int.TryParse(_configuration["Email:SmtpPort"], out var port) ? port : 587;
        var usuarioSmtp = _configuration["Email:Usuario"];
        var passwordSmtp = _configuration["Email:Password"];
        var remitente = _configuration["Email:Remitente"] ?? usuarioSmtp;
        var nombreRemitente = _configuration["Email:NombreRemitente"] ?? "OficiosApp";

        if (string.IsNullOrWhiteSpace(usuarioSmtp) || string.IsNullOrWhiteSpace(passwordSmtp) || string.IsNullOrWhiteSpace(remitente))
        {
            _logger.LogWarning(
                "SMTP no configurado (falta Email:Usuario/Email:Password). Código OTP generado para {Email}: {Codigo} (válido por 15 minutos).",
                emailDestino, codigo);
            return false;
        }

        try
        {
            using var mensaje = new MailMessage
            {
                From = new MailAddress(remitente, nombreRemitente),
                Subject = "Tu código para restablecer la contraseña — OficiosApp",
                IsBodyHtml = true,
                Body = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 480px; margin: 0 auto; padding: 24px; border: 1px solid #e2e8f0; border-radius: 12px;'>
                        <h2 style='color: #1e293b; margin-top: 0;'>OficiosApp — Recuperación de contraseña</h2>
                        <p style='color: #475569; font-size: 14px;'>Hola <strong>{WebUtility.HtmlEncode(nombreUsuario)}</strong>,</p>
                        <p style='color: #475569; font-size: 14px;'>Recibimos una solicitud para restablecer tu contraseña. Ingresá el siguiente código de verificación:</p>
                        <div style='text-align: center; margin: 24px 0;'>
                            <span style='display: inline-block; font-size: 32px; font-weight: 800; letter-spacing: 6px; padding: 12px 24px; background-color: #f8fafc; border: 2px dashed #f59e0b; border-radius: 10px; color: #0f172a;'>
                                {codigo}
                            </span>
                        </div>
                        <p style='color: #64748b; font-size: 12px;'>Este código vence en <strong>15 minutos</strong> y es de un solo uso. Si no solicitaste este cambio, podés ignorar este correo.</p>
                    </div>"
            };

            mensaje.To.Add(emailDestino);

            using var smtp = new SmtpClient(smtpHost, smtpPort)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(usuarioSmtp, passwordSmtp)
            };

            await smtp.SendMailAsync(mensaje);
            _logger.LogInformation("Correo de recuperación enviado correctamente a {Email}", emailDestino);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar correo SMTP a {Email}. Código OTP generado: {Codigo}", emailDestino, codigo);
            return false;
        }
    }
}

