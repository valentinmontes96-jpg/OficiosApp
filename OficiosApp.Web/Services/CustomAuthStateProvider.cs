using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace OficiosApp.Web.Services;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private readonly ProtectedLocalStorage _localStorage;
    private readonly ClaimsPrincipal _anonymous = new(new ClaimsIdentity());
    private string? _tokenActual;
    private bool _cargandoTokenDesdeStorage = false;

    public CustomAuthStateProvider(ProtectedLocalStorage localStorage)
    {
        _localStorage = localStorage;
    }

    public async Task<string?> GetTokenAsync()
    {
        // 1. Si ya lo tenemos en memoria, retornar INMEDIATAMENTE sin interop JS
        if (!string.IsNullOrWhiteSpace(_tokenActual))
            return _tokenActual;

        // 2. Si ya hay una lectura en curso, esperar un instante para no colisionar en JS
        if (_cargandoTokenDesdeStorage)
        {
            var intentos = 0;
            while (_cargandoTokenDesdeStorage && intentos < 20)
            {
                await Task.Delay(50);
                intentos++;
            }
            return _tokenActual;
        }

        try
        {
            _cargandoTokenDesdeStorage = true;
            var userSessionResult = await _localStorage.GetAsync<string>("authToken");
            if (userSessionResult.Success && !string.IsNullOrWhiteSpace(userSessionResult.Value))
            {
                _tokenActual = userSessionResult.Value;
                return _tokenActual;
            }
        }
        catch
        {
            // Falla esperada si aún no montó JS o hubo desconexión temporal
        }
        finally
        {
            _cargandoTokenDesdeStorage = false;
        }

        return null;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await GetTokenAsync();

        if (string.IsNullOrWhiteSpace(token))
            return new AuthenticationState(_anonymous);

        try
        {
            var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt"));
            return new AuthenticationState(claimsPrincipal);
        }
        catch
        {
            return new AuthenticationState(_anonymous);
        }
    }

    public async Task UpdateAuthenticationState(string? token)
    {
        ClaimsPrincipal claimsPrincipal;
        _tokenActual = token; // Se guarda en memoria primero

        if (!string.IsNullOrWhiteSpace(token))
        {
            try
            {
                await _localStorage.SetAsync("authToken", token);
            }
            catch
            {
                // Ignorar error si se desconecta momentáneamente el interop
            }
            claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt"));
        }
        else
        {
            try
            {
                await _localStorage.DeleteAsync("authToken");
            }
            catch { }
            claimsPrincipal = _anonymous;
        }

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(claimsPrincipal)));
    }

    public static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        var partes = jwt.Split('.');
        if (partes.Length < 2)
            return Enumerable.Empty<Claim>();

        var jsonBytes = ParseBase64WithoutPadding(partes[1]);
        var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonBytes);

        if (keyValuePairs == null)
            return Enumerable.Empty<Claim>();

        var claims = new List<Claim>();
        string? idRolNormalizado = null;
        string? nombreNormalizado = null;

        foreach (var kvp in keyValuePairs)
        {
            if (kvp.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in kvp.Value.EnumerateArray())
                {
                    var val = ExtraerTexto(item);
                    claims.Add(new Claim(kvp.Key, val));
                    idRolNormalizado ??= DetectarIdRol(kvp.Key, val);
                }
            }
            else
            {
                var val = ExtraerTexto(kvp.Value);
                claims.Add(new Claim(kvp.Key, val));
                idRolNormalizado ??= DetectarIdRol(kvp.Key, val);

                if (nombreNormalizado == null &&
                    (kvp.Key.Equals("unique_name", StringComparison.OrdinalIgnoreCase) ||
                     kvp.Key.Equals("name", StringComparison.OrdinalIgnoreCase) ||
                     kvp.Key.Equals(ClaimTypes.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    nombreNormalizado = val;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(idRolNormalizado) &&
            !claims.Any(c => c.Type == "IdRol" && c.Value == idRolNormalizado))
        {
            claims.Add(new Claim("IdRol", idRolNormalizado));
        }

        if (!string.IsNullOrWhiteSpace(nombreNormalizado) &&
            !claims.Any(c => c.Type == ClaimTypes.Name))
        {
            claims.Add(new Claim(ClaimTypes.Name, nombreNormalizado));
        }

        return claims;
    }

    private static string ExtraerTexto(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString() ?? string.Empty,
        JsonValueKind.Number => element.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null => string.Empty,
        _ => element.ToString()
    };

    private static string? DetectarIdRol(string claimKey, string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return null;

        var esClaveRol =
            claimKey.Equals("IdRol", StringComparison.OrdinalIgnoreCase) ||
            claimKey.Equals("role", StringComparison.OrdinalIgnoreCase) ||
            claimKey.Equals("roles", StringComparison.OrdinalIgnoreCase) ||
            claimKey.Equals(ClaimTypes.Role, StringComparison.OrdinalIgnoreCase);

        if (!esClaveRol)
            return null;

        var v = valor.Trim();
        if (v == "1" || v.Contains("Admin", StringComparison.OrdinalIgnoreCase))
            return "1";
        if (v == "3" || v.Contains("Pro", StringComparison.OrdinalIgnoreCase))
            return "3";
        if (v == "2" || v.Contains("Cli", StringComparison.OrdinalIgnoreCase))
            return "2";

        return v;
    }

    private static byte[] ParseBase64WithoutPadding(string base64)
    {
        // Convertir Base64Url (RFC 7515) a Base64 estándar antes de decodificar
        base64 = base64.Replace('-', '+').Replace('_', '/');
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        return Convert.FromBase64String(base64);
    }
}