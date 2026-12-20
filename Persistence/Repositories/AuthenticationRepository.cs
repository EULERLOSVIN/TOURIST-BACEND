using Application.DTOs.Authentication;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Persistence.Context;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Persistence.Repositories
{
    public class AuthenticationRepository : IAuthenticationRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthenticationRepository(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
        {
            // 1. Buscamos al usuario usando la entidad nativa de la capa de Persistencia
            var account = await _context.Accounts
                .Include(a => a.IdRoleNavigation)
                .Include(a => a.IdAccountStateNavigation)
                .FirstOrDefaultAsync(a => a.Email == request.Email);

            if (account == null)
            {
                return new LoginResponseDto
                {
                    IsSuccess = false,
                    Message = "El correo electrónico o la contraseña son incorrectos."
                };
            }

            // 2. Validación del estado de la cuenta administrativa
            if (account.IdAccountStateNavigation.Name != "Activo")
            {
                return new LoginResponseDto
                {
                    IsSuccess = false,
                    Message = "Esta cuenta se encuentra inactiva."
                };
            }

            // 3. Solución al error BinaryReader: Forzamos el uso de la librería BCrypt global
            bool isValidPassword = global::BCrypt.Net.BCrypt.Verify(request.Password, account.PasswordHash);
            if (!isValidPassword)
            {
                return new LoginResponseDto
                {
                    IsSuccess = false,
                    Message = "El correo electrónico o la contraseña son incorrectos."
                };
            }

            // 4. Generar el Token JWT pasándole el modelo de Persistencia
            string token = GenerateJwtToken(account);

            return new LoginResponseDto
            {
                IsSuccess = true,
                Message = "Autenticación exitosa.",
                Token = token,
                IdAccount = account.IdAccount,
                IdRole = account.IdRole,
                Name = account.Name,
                Role = account.IdRoleNavigation.Name
            };
        }

        public Task<bool> LogoutAsync(string token)
        {
            return Task.FromResult(true);
        }

        // Usamos el tipo exacto generado por Entity Framework en esta capa (Persistence.Account)
        private string GenerateJwtToken(Persistence.Account account)
        {
            var tokenHandler = new JwtSecurityTokenHandler();

            // SEGURIDAD CRÍTICA: Se extrae la clave súper sensible desde las variables del entorno del servidor 
            // o desde el appsettings.json cifrado. Nunca se expone directamente en texto plano en el código.
            var secretKey = _configuration["Jwt:Key"];
            if (string.IsNullOrEmpty(secretKey))
            {
                throw new InvalidOperationException("La clave secreta JWT no ha sido configurada en el servidor.");
            }

            var key = Encoding.UTF8.GetBytes(secretKey);

            var claims = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, account.IdAccount.ToString()),
                new Claim(ClaimTypes.Name, account.Name),
                new Claim(ClaimTypes.Email, account.Email),
                new Claim(ClaimTypes.Role, account.IdRoleNavigation.Name),
                new Claim("Dni", account.Dni)
            });

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = claims,
                Expires = DateTime.UtcNow.AddHours(8),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        // Asegúrate de incluir este método dentro de la clase de tu repositorio existente
        public async Task<bool> RegisterAsync(RegisterRequestDto request)
        {
            // 1. Validar si ya existe una cuenta con el mismo Email o DNI para evitar duplicados
            bool accountExists = await _context.Accounts.AnyAsync(a => a.Email == request.Email || a.Dni == request.Dni);
            if (accountExists)
            {
                return false;
            }

            // 2. Encriptar la contraseña usando el BCrypt global para evitar problemas con BinaryReader
            string hashedPassword = global::BCrypt.Net.BCrypt.HashPassword(request.Password);

            // 3. Crear la entidad utilizando el modelo exclusivo de tu capa de Persistencia
            var newAccount = new Persistence.Account
            {
                Dni = request.Dni,
                Name = request.Name,
                Email = request.Email,
                PasswordHash = hashedPassword,
                RegistrationDate = DateTime.Now,
                IdRole = request.IdRole,
                IdAccountState = request.IdAccountState
            };

            // 4. Guardar los cambios en la base de datos de SQL Server
            await _context.Accounts.AddAsync(newAccount);
            return await _context.SaveChangesAsync() > 0;
        }

        // ---- EDITAR USUARIO ----
        public async Task<bool> UpdateAsync(UpdateUserRequestDto request)
        {
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.IdAccount == request.IdAccount);
            if (account == null) return false;

            // Validar duplicados de DNI o Email excluyendo al usuario actual
            bool isDuplicate = await _context.Accounts.AnyAsync(a =>
                (a.Email == request.Email || a.Dni == request.Dni) && a.IdAccount != request.IdAccount);
            if (isDuplicate) return false;

            account.Dni = request.Dni;
            account.Name = request.Name;
            account.Email = request.Email;
            account.IdRole = request.IdRole;
            account.IdAccountState = request.IdAccountState;

            // Si se envió una nueva contraseña en el DTO, se vuelve a encriptar
            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                account.PasswordHash = global::BCrypt.Net.BCrypt.HashPassword(request.Password);
            }

            _context.Accounts.Update(account);
            return await _context.SaveChangesAsync() > 0;
        }

        // ---- ELIMINAR USUARIO ----
        public async Task<bool> DeleteAsync(int idAccount)
        {
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.IdAccount == idAccount);
            if (account == null) return false;

            _context.Accounts.Remove(account);
            return await _context.SaveChangesAsync() > 0;
        }

        // ---- DETALLES DE USUARIO ----
        public async Task<UserDetailsDto?> GetByIdAsync(int idAccount)
        {
            return await _context.Accounts
                .Include(a => a.IdRoleNavigation)
                .Include(a => a.IdAccountStateNavigation)
                .Where(a => a.IdAccount == idAccount)
                .Select(a => new UserDetailsDto
                {
                    IdAccount = a.IdAccount,
                    Dni = a.Dni,
                    Name = a.Name,
                    Email = a.Email,
                    RegistrationDate = a.RegistrationDate,
                    IdRole = a.IdRole,
                    RoleName = a.IdRoleNavigation.Name, // Asegúrate de que coincida con tu mapeo de base de datos
                    IdAccountState = a.IdAccountState,
                    StateName = a.IdAccountStateNavigation.Name
                })
                .FirstOrDefaultAsync();
        }

        public async Task<PagedResultDto<UserDetailsDto>> GetPagedUsersAsync(UserFilterRequestDto filter)
        {
            // 1. Iniciamos la consulta apuntando al modelo exclusivo de Persistencia
            var query = _context.Accounts
                .Include(a => a.IdRoleNavigation)
                .Include(a => a.IdAccountStateNavigation)
                .Where(a => a.IdRoleNavigation.Name.ToLower() != "turista") // Excluye el rol Turista
                .AsQueryable();

            // 2. Filtro de Texto Libre (Buscador: Nombre, Correo o DNI)
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                string term = filter.SearchTerm.Trim().ToLower();
                query = query.Where(a => a.Name.ToLower().Contains(term) ||
                                         a.Email.ToLower().Contains(term) ||
                                         a.Dni.Contains(term));
            }

            // 3. Filtro por Rol (Si el usuario selecciona uno específico en el combobox)
            if (filter.IdRole.HasValue && filter.IdRole.Value > 0)
            {
                query = query.Where(a => a.IdRole == filter.IdRole.Value);
            }

            // 4. Filtro por Estado de Cuenta (Activo / Inactivo)
            if (filter.IdAccountState.HasValue && filter.IdAccountState.Value > 0)
            {
                query = query.Where(a => a.IdAccountState == filter.IdAccountState.Value);
            }

            // 5. Obtener el total de registros que cumplen las condiciones antes de paginar
            int totalItems = await query.CountAsync();

            // 6. Aplicar paginación eficiente (Skip y Take) y mapear al DTO final
            var items = await query
                .OrderByDescending(a => a.RegistrationDate) // Los más recientes primero
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new UserDetailsDto
                {
                    IdAccount = a.IdAccount,
                    Dni = a.Dni,
                    Name = a.Name,
                    Email = a.Email,
                    RegistrationDate = a.RegistrationDate,
                    IdRole = a.IdRole,
                    RoleName = a.IdRoleNavigation.Name,
                    IdAccountState = a.IdAccountState,
                    StateName = a.IdAccountStateNavigation.Name
                })
                .ToListAsync();

            // 7. Calcular metadatos para las páginas de la UI
            int totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);

            return new PagedResultDto<UserDetailsDto>
            {
                Items = items,
                TotalItems = totalItems,
                PageNumber = filter.PageNumber,
                TotalPages = totalPages
            };
        }


        // ---- METADATOS Y CONTADORES INICIALES PARA EL DASHBOARD DE TRABAJADORES ----
        public async Task<WorkersPageSummaryDto> GetWorkersPageSummaryAsync(CancellationToken cancellationToken)
        {
            // 1. Calculamos los conteos de manera eficiente basándonos en los nombres o IDs de los roles activos
            int superAdmins = await _context.Accounts
                .CountAsync(a => a.IdRoleNavigation.Name == "Super Admin" && a.IdAccountStateNavigation.Name == "Activo", cancellationToken);

            int editors = await _context.Accounts
                .CountAsync(a => a.IdRoleNavigation.Name == "Editor de Contenido" && a.IdAccountStateNavigation.Name == "Activo", cancellationToken);

            int support = await _context.Accounts
                .CountAsync(a => a.IdRoleNavigation.Name == "Soporte Técnico" && a.IdAccountStateNavigation.Name == "Activo", cancellationToken);

            // 2. Extraemos los listados maestros de roles y estados para alimentar tus componentes <select>
            var roles = await _context.Set<Persistence.Role>() // Ajusta 'Role' al nombre exacto de tu entidad de rol si varía
                .Select(r => new RoleLookupDto
                {
                    IdRole = r.IdRole,
                    RoleName = r.Name
                })
                .ToListAsync(cancellationToken);

            var states = await _context.Set<Persistence.AccountState>() // Ajusta 'AccountState' al nombre exacto de tu entidad si varía
                .Select(s => new AccountStateLookupDto
                {
                    IdAccountState = s.IdAccountState,
                    StateName = s.Name
                })
                .ToListAsync(cancellationToken);

            // 3. Devolvemos el DTO consolidado con la estructura necesaria para tu UI
            return new WorkersPageSummaryDto
            {
                SuperAdminsCount = superAdmins,
                ContentEditorsCount = editors,
                SupportStaffCount = support,
                Roles = roles,
                AccountStates = states
            };
        }

    }
}