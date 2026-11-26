// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Security.Claims;
using System.Text;
using MesaLibre.Api.Dtos;
using MesaLibre.Domain.Entidades;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MesaLibre.Api.Seguridad;

/// <summary>
/// Crea el JWT firmado que se devuelve en el login. Se registra como Singleton.
/// </summary>
public class GeneradorTokens(IOptions<JwtOpciones> opciones)
{
    /// <summary>JWT no define un nombre estándar para el rol; "role" es el habitual.</summary>
    public const string RolClaim = "role";

    private readonly JwtOpciones _jwt = opciones.Value;
    private readonly JsonWebTokenHandler _handler = new();

    public TokenRespuesta Generar(Usuario usuario)
    {
        DateTime ahora = DateTime.UtcNow;
        DateTime expira = ahora.AddMinutes(_jwt.MinutosExpiracion);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Emisor,
            Audience = _jwt.Audiencia,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,

            // Lo que va dentro del token. Nada secreto: un JWT se puede leer sin la clave,
            // la clave solo sirve para que nadie lo pueda modificar
            Subject = new ClaimsIdentity(new[]
            {
                // Nombres estándar de JWT: sub (id), name, role y jti (id único del token).
                // "exp" (expiración) lo añade el handler a partir de Expires.
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Name, usuario.NombreUsuario),
                new Claim(RolClaim, usuario.Rol),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            }),

            SigningCredentials = new SigningCredentials(CrearClave(_jwt.Clave), SecurityAlgorithms.HmacSha256)
        };

        return new TokenRespuesta
        {
            Token = _handler.CreateToken(descriptor),
            Expira = expira,
            ExpiraEnSegundos = _jwt.MinutosExpiracion * 60,
            NombreUsuario = usuario.NombreUsuario,
            Rol = usuario.Rol
        };
    }

    /// <summary>La misma clave sirve para firmar (aquí) y para validar (en Program.cs).</summary>
    public static SymmetricSecurityKey CrearClave(string clave) => new(Encoding.UTF8.GetBytes(clave));
}
