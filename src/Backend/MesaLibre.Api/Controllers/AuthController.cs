// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Api.Dtos;
using MesaLibre.Api.Seguridad;
using MesaLibre.Data.Interfaces;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Logging;
using MesaLibre.Domain.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace MesaLibre.Api.Controllers;

/// <summary>
/// Login, registro y datos del usuario del token.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController(IUsuarioRepository usuarios, GeneradorTokens generador,
    IPasswordHasher<Usuario> hasher) : ControllerBase
{
    /// <summary>
    /// POST api/auth/login
    /// Devuelve el JWT y su fecha de expiración si usuario y contraseña son correctos.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<TokenRespuesta>> Login(CredencialesPeticion peticion)
    {
        Usuario? usuario = await usuarios.ObtenerPorNombreAsync(peticion.NombreUsuario);

        // Mismo mensaje si no existe o si la contraseña falla: no se revela qué usuarios hay
        if (usuario is null ||
            hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, peticion.Contrasena) == PasswordVerificationResult.Failed)
        {
            Logger.Aviso($"Login fallido para '{peticion.NombreUsuario}'.");
            return Unauthorized(new { mensaje = "Usuario o contraseña incorrectos." });
        }

        Logger.Info($"Login correcto: {usuario.NombreUsuario} ({usuario.Rol}).");
        return Ok(generador.Generar(usuario));
    }

    /// <summary>
    /// POST api/auth/registro
    /// Crea un usuario con rol Usuario y lo deja ya logueado (devuelve su token).
    /// </summary>
    [AllowAnonymous]
    [HttpPost("registro")]
    public async Task<ActionResult<TokenRespuesta>> Registro(CredencialesPeticion peticion)
    {
        // Reglas solo del registro: en el login no se revela la política de contraseñas
        if (peticion.NombreUsuario.Trim().Length < 3)
            return BadRequest(new { mensaje = "El nombre de usuario debe tener al menos 3 caracteres." });

        if (peticion.Contrasena.Length < 8)
            return BadRequest(new { mensaje = "La contraseña debe tener al menos 8 caracteres." });

        if (await usuarios.ExisteAsync(peticion.NombreUsuario))
        {
            Logger.Aviso($"Registro rechazado: '{peticion.NombreUsuario}' ya existe.");
            return Conflict(new { mensaje = $"El usuario '{peticion.NombreUsuario}' ya existe." });
        }

        Usuario nuevo = new()
        {
            NombreUsuario = peticion.NombreUsuario,
            Rol = Roles.Usuario
        };
        nuevo.PasswordHash = hasher.HashPassword(nuevo, peticion.Contrasena);

        Usuario creado = await usuarios.CrearAsync(nuevo);

        Logger.Info($"Usuario registrado: {creado.NombreUsuario} (Id {creado.Id}).");
        return CreatedAtAction(nameof(Yo), null, generador.Generar(creado));
    }

    /// <summary>
    /// GET api/auth/yo
    /// Lee los datos del propio token: sirve para comprobar que el token llega y es válido.
    /// </summary>
    [Authorize]
    [HttpGet("yo")]
    public IActionResult Yo()
    {
        string? exp = User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;

        // Objeto anónimo: solo lo usa este endpoint de comprobación
        return Ok(new
        {
            id = int.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out int id) ? id : 0,
            nombreUsuario = User.Identity?.Name ?? string.Empty,
            rol = User.FindFirst(GeneradorTokens.RolClaim)?.Value ?? string.Empty,
            expira = long.TryParse(exp, out long segundos)
                ? DateTimeOffset.FromUnixTimeSeconds(segundos).UtcDateTime
                : (DateTime?)null
        });
    }
}
