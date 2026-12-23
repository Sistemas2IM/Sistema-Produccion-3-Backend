using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Sistema_Produccion_3_Backend.DTO.LoginAuth;
using Sistema_Produccion_3_Backend.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Sistema_Produccion_3_Backend.Services
{
    public class AuthService : IAuthService
    {
        private readonly base_nuevaContext _context;
        private readonly IConfiguration _configuration;

        public AuthService(base_nuevaContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<AuthResponse> AuthResponse(LoginDto login)
        {
            var userFound = _context.usuario.FirstOrDefault(x => x.user == login.User);

            if (userFound == null)
            {
                return await Task.FromResult<AuthResponse>(null);
            }
            if (userFound.user == login.User && !BCrypt.Net.BCrypt.Verify(login.Password, userFound.password))
            {
                return new AuthResponse { result = false, message = "Contraseña incorrecta" };
            }
            // Usuario inactivo: credenciales válidas, pero sin acceso
            if (userFound.status != true)
            {
                return new AuthResponse { result = false, message = "El usuario se encuentra inactivo. Contacte al administrador." };
            }


            string token = GenerateToken(userFound.user);
            string refreshToken = GenerateRefreshToken();

            return await SaveTokens(userFound.user, token, refreshToken);
        }

        public async Task<AuthResponse> RefreshTokenResponse(TokenDto refreshToken, string user)
        {
            var refreshTokenEncontrado = await _context.refreshToken.FirstOrDefaultAsync(x =>
                x.token == refreshToken.Token &&
                x.refreshToken1 == refreshToken.RefreshToken &&
                x.user == refreshToken.User);

            if (refreshTokenEncontrado == null)
                return new AuthResponse { result = false, message = "No existe refresh Token" };

            // El refresh token vence si no se usa dentro de JWTSetting:diasRefreshToken desde que venció su token.
            // Como cada renovación crea un par nuevo, el plazo se reinicia con el uso (vencimiento por inactividad).
            if (RefreshTokenVencido(refreshTokenEncontrado.token))
            {
                _context.refreshToken.Remove(refreshTokenEncontrado);
                await _context.SaveChangesAsync();
                return new AuthResponse { result = false, message = "La sesión venció. Inicia sesión de nuevo." };
            }

            var usuarioActivo = await _context.usuario.AnyAsync(u => u.user == user && u.status == true);
            if (!usuarioActivo)
            {
                _context.refreshToken.Remove(refreshTokenEncontrado);
                await _context.SaveChangesAsync();
                return new AuthResponse { result = false, message = "El usuario se encuentra inactivo. Contacte al administrador." };
            }

            var refreshTokenCreado = GenerateRefreshToken();
            var tokenCreado = GenerateToken(user);

            // Rotación: el par usado se borra en el mismo SaveChanges que crea el nuevo, así no puede volver a usarse.
            _context.refreshToken.Remove(refreshTokenEncontrado);
            _context.refreshToken.Add(new refreshToken
            {
                user = user,
                token = tokenCreado,
                refreshToken1 = refreshTokenCreado,
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Otra petición ya usó este refresh token al mismo tiempo.
                return new AuthResponse { result = false, message = "No existe refresh Token" };
            }

            return new AuthResponse { token = tokenCreado, refreshToken = refreshTokenCreado, result = true, message = "Oki" };
        }

        public async Task<RegisterResponse> RegisterUser(RegisterDto register)
        {
            var existingUser = _context.usuario.FirstOrDefault(x => x.user == register.User);

            if (existingUser != null)
            {
                return new RegisterResponse { result = false, message = "Este usuario ya existe" };
            }

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(register.Password);

            var newUser = new usuario
            {
                idRol = register.idRol,
                idCargo = register.idCargo,
                idArea = register.idArea,
                user = register.User,
                nombres = register.Nombres,
                apellidos = register.Apellidos,
                email = register.Email,
                password = hashedPassword,
                fechaDeCreacion = DateTime.Now,
                status = true,
            };

            await _context.usuario.AddAsync(newUser);
            await _context.SaveChangesAsync();

            string token = GenerateToken(newUser.user.ToString());
            string refreshToken = GenerateRefreshToken();

            return new RegisterResponse { result = true, message = "Usuario Registrado" };
        }

        // -----------------------------------------------------------------------------------------------

        public async Task<RegisterResponse> UpdateUser(UpdateUserDto update)
        {
            // Buscar el usuario existente
            var existingUser = await _context.usuario.FindAsync(update.User);

            if (existingUser == null)
            {
                return new RegisterResponse { result = false, message = "Usuario no encontrado" };
            }

            // Actualizar los campos necesarios
            existingUser.idRol = update.idRol ?? existingUser.idRol;
            existingUser.idCargo = update.idCargo ?? existingUser.idCargo;
            existingUser.idArea = update.idArea ?? existingUser.idArea;
            existingUser.nombres = update.Nombres ?? existingUser.nombres;
            existingUser.apellidos = update.Apellidos ?? existingUser.apellidos;
            existingUser.email = update.Email ?? existingUser.email;
            existingUser.status = update.status ?? existingUser.status;

            // Si se incluye una nueva contraseña, se actualiza
            if (!string.IsNullOrEmpty(update.Password))
            {
                existingUser.password = BCrypt.Net.BCrypt.HashPassword(update.Password);
            }

            // Si se incluye un nuevo PIN, se guarda solo su hash
            if (!string.IsNullOrEmpty(update.Pin))
            {
                if (!PinHasher.EsPinValido(update.Pin))
                {
                    return new RegisterResponse { result = false, message = "El PIN debe tener de 4 a 6 dígitos" };
                }

                existingUser.pinHash = PinHasher.HashPin(update.Pin);
                existingUser.pinActualizado = DateTime.Now;
            }

            // Actualizar la fecha de modificación (opcional)
            existingUser.ultimaActualizacion = DateTime.Now;

            // Guardar cambios
            _context.usuario.Update(existingUser);
            await _context.SaveChangesAsync();

            // Retornar respuesta
            return new RegisterResponse { result = true, message = "Usuario actualizado con éxito" };
        }


        // ------------------------------------------------------------------------------------------------------

        private string GenerateToken(string idUser)
        {
            var key = _configuration.GetValue<string>("JWTSetting:securitykey");
            var keyBytes = Encoding.ASCII.GetBytes(key);

            var claims = new ClaimsIdentity();
            claims.AddClaim(new Claim(ClaimTypes.NameIdentifier, idUser));

            var credentialsToken = new SigningCredentials
                (
                new SymmetricSecurityKey(keyBytes),
                SecurityAlgorithms.HmacSha256Signature
                );

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = claims,
                Expires = DateTime.UtcNow.AddMinutes(MinutosToken()),
                SigningCredentials = credentialsToken
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenConfiguration = tokenHandler.CreateToken(tokenDescriptor);

            string token = tokenHandler.WriteToken(tokenConfiguration);

            return token;
        }

        // Duración del token en minutos (JWTSetting:minutosToken). Si no está configurada se mantiene 1 minuto, como antes.
        private int MinutosToken()
        {
            var minutos = _configuration.GetValue<int?>("JWTSetting:minutosToken") ?? 1;
            return minutos > 0 ? minutos : 1;
        }

        // Días que un refresh token sigue sirviendo después de vencer su token (JWTSetting:diasRefreshToken). Si falta, 30.
        private int DiasRefreshToken()
        {
            var dias = _configuration.GetValue<int?>("JWTSetting:diasRefreshToken") ?? 30;
            return dias > 0 ? dias : 30;
        }

        // El token guardado ya coincide con la fila de la BD, así que basta con leer su fecha de vencimiento.
        private bool RefreshTokenVencido(string token)
        {
            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(token))
                return true;

            var venceToken = handler.ReadJwtToken(token).ValidTo;
            return venceToken.AddDays(DiasRefreshToken()) < DateTime.UtcNow;
        }

        private string GenerateRefreshToken()
        {
            var byteArray = new byte[64];
            var refreshToken = "";

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(byteArray);
                refreshToken = Convert.ToBase64String(byteArray);
            }
            return refreshToken;
        }

        private async Task<AuthResponse> SaveTokens(string user, string token, string refreshToken)
        {
            var existingToken = await _context.refreshToken.FirstOrDefaultAsync(rt => rt.user == user && rt.token == token);

            if (existingToken != null)
            {
                return new AuthResponse
                {
                    token = existingToken.token,
                    refreshToken = existingToken.refreshToken1,
                    result = true,
                    message = "Ya existe el Token"
                };
            }

            // Limpieza: al iniciar sesión se borran los pares vencidos del usuario (cada uno tiene pocas filas).
            var tokensUsuario = await _context.refreshToken.Where(rt => rt.user == user).ToListAsync();
            _context.refreshToken.RemoveRange(tokensUsuario.Where(rt => RefreshTokenVencido(rt.token)));

            var rfToken = new refreshToken
            {
                user = user,
                token = token,
                refreshToken1 = refreshToken,
            };

            await _context.refreshToken.AddAsync(rfToken);
            await _context.SaveChangesAsync();

            return new AuthResponse { token = token, refreshToken = refreshToken, result = true, message = "Oki" };
        }
    }
}
