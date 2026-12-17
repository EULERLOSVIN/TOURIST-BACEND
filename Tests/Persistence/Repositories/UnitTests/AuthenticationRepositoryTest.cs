using Application.DTOs.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence;
using Persistence.Context;
using Persistence.Repositories;

namespace Tests.Persistence.Repositories.UnitTests
{
    public class AuthenticationRepositoryTest
    {
        private ApplicationDbContext GetInMemoryContext()
        {
            var serviceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .UseInternalServiceProvider(serviceProvider)
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            return new ApplicationDbContext(options);
        }

        private IConfiguration GetJwtConfiguration(string? secretKey = "ClaveSecretaSuperSeguraParaPruebasUnitariasJWT2026!")
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "TingoGoApi",
                ["Jwt:Audience"] = "TingoGoClient"
            };

            if (secretKey != null)
            {
                settings["Jwt:Key"] = secretKey;
            }

            return new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();
        }

        private async Task SeedCatalogsAsync(ApplicationDbContext context)
        {
            await context.Set<Role>().AddRangeAsync(
                new Role { IdRole = 1, Name = "Super Admin" },
                new Role { IdRole = 2, Name = "Editor de Contenido" },
                new Role { IdRole = 3, Name = "Soporte Técnico" }
            );

            await context.Set<AccountState>().AddRangeAsync(
                new AccountState { IdAccountState = 1, Name = "Activo" },
                new AccountState { IdAccountState = 2, Name = "Inactivo" }
            );

            await context.SaveChangesAsync();
        }

        #region 1. LoginAsync

        [Fact]
        public async Task LoginAsync_WhenEmailDoesNotExist_ShouldReturnFailedResponse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            var request = new LoginRequestDto
            {
                Email = "noexiste@tingogo.pe",
                Password = "Password123!"
            };

            // 2. ACT
            var result = await repository.LoginAsync(request);

            // 3. ASSERT
            Assert.False(result.IsSuccess);
            Assert.True(string.IsNullOrEmpty(result.Token));
            Assert.Equal("El correo electrónico o la contraseña son incorrectos.", result.Message);
        }

        [Fact]
        public async Task LoginAsync_WhenAccountIsInactive_ShouldReturnInactiveAccountMessage()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 1,
                Dni = "12345678",
                Name = "Usuario Inactivo",
                Email = "inactivo@tingogo.pe",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
                IdRole = 1,
                IdAccountState = 2 // Inactivo
            });
            await context.SaveChangesAsync();

            var request = new LoginRequestDto
            {
                Email = "inactivo@tingogo.pe",
                Password = "Password123!"
            };

            // 2. ACT
            var result = await repository.LoginAsync(request);

            // 3. ASSERT
            Assert.False(result.IsSuccess);
            Assert.True(string.IsNullOrEmpty(result.Token));
            Assert.Equal("Esta cuenta se encuentra inactiva.", result.Message);
        }

        [Fact]
        public async Task LoginAsync_WhenPasswordIsInvalid_ShouldReturnFailedResponse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 1,
                Dni = "12345678",
                Name = "Admin Tingo",
                Email = "admin@tingogo.pe",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("PasswordCorrecto123!"),
                IdRole = 1,
                IdAccountState = 1 // Activo
            });
            await context.SaveChangesAsync();

            var request = new LoginRequestDto
            {
                Email = "admin@tingogo.pe",
                Password = "PasswordIncorrecto!"
            };

            // 2. ACT
            var result = await repository.LoginAsync(request);

            // 3. ASSERT
            Assert.False(result.IsSuccess);
            Assert.True(string.IsNullOrEmpty(result.Token));
            Assert.Equal("El correo electrónico o la contraseña son incorrectos.", result.Message);
        }

        [Fact]
        public async Task LoginAsync_WhenCredentialsAreValid_ShouldReturnSuccessAndJwtToken()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 10,
                Dni = "71234567",
                Name = "Euler Martinez",
                Email = "euler@tingogo.pe",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("ClaveSegura2026!"),
                IdRole = 1,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            var request = new LoginRequestDto
            {
                Email = "euler@tingogo.pe",
                Password = "ClaveSegura2026!"
            };

            // 2. ACT
            var result = await repository.LoginAsync(request);

            // 3. ASSERT
            Assert.True(result.IsSuccess);
            Assert.Equal("Autenticación exitosa.", result.Message);
            Assert.False(string.IsNullOrWhiteSpace(result.Token));
            Assert.Equal(10, result.IdAccount);
            Assert.Equal(1, result.IdRole);
            Assert.Equal("Euler Martinez", result.Name);
            Assert.Equal("Super Admin", result.Role);
        }

        #endregion

        #region 2. LogoutAsync

        [Fact]
        public async Task LogoutAsync_WhenTokenProvided_ShouldReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var result = await repository.LogoutAsync("sample.jwt.token");

            // 3. ASSERT
            Assert.True(result);
        }

        [Fact]
        public async Task LogoutAsync_WhenTokenIsEmpty_ShouldReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var result = await repository.LogoutAsync(string.Empty);

            // 3. ASSERT
            Assert.True(result);
        }

        [Fact]
        public async Task LogoutAsync_WhenCalled_ShouldNotModifyDatabaseAccounts()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 1,
                Dni = "11111111",
                Name = "Usuario",
                Email = "user@tingogo.pe",
                PasswordHash = "hash",
                IdRole = 1,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.LogoutAsync("token_123");

            // 3. ASSERT
            Assert.True(result);
            Assert.Equal(1, await context.Accounts.CountAsync());
        }

        [Fact]
        public async Task LogoutAsync_WhenCalledMultipleTimes_ShouldRemainIdempotent()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var first = await repository.LogoutAsync("token_a");
            var second = await repository.LogoutAsync("token_a");

            // 3. ASSERT
            Assert.True(first);
            Assert.True(second);
        }

        #endregion

        #region 3. RegisterAsync

        [Fact]
        public async Task RegisterAsync_WhenEmailAlreadyExists_ShouldReturnFalseWithoutCreatingAccount()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 1,
                Dni = "10000001",
                Name = "Existente",
                Email = "duplicado@tingogo.pe",
                PasswordHash = "hash",
                IdRole = 2,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            var request = new RegisterRequestDto
            {
                Dni = "20000002",
                Name = "Nuevo Usuario",
                Email = "duplicado@tingogo.pe",
                Password = "Password123!",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var result = await repository.RegisterAsync(request);

            // 3. ASSERT
            Assert.False(result);
            Assert.Equal(1, await context.Accounts.CountAsync());
        }

        [Fact]
        public async Task RegisterAsync_WhenDniAlreadyExists_ShouldReturnFalseWithoutCreatingAccount()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 1,
                Dni = "45678912",
                Name = "Existente DNI",
                Email = "primero@tingogo.pe",
                PasswordHash = "hash",
                IdRole = 2,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            var request = new RegisterRequestDto
            {
                Dni = "45678912",
                Name = "Segundo Usuario",
                Email = "segundo@tingogo.pe",
                Password = "Password123!",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var result = await repository.RegisterAsync(request);

            // 3. ASSERT
            Assert.False(result);
            Assert.Equal(1, await context.Accounts.CountAsync());
        }

        [Fact]
        public async Task RegisterAsync_WhenDataIsValid_ShouldHashPasswordSaveAccountAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            var request = new RegisterRequestDto
            {
                Dni = "75849612",
                Name = "Ana Torres",
                Email = "ana.torres@tingogo.pe",
                Password = "MiPasswordSecreto123!",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var result = await repository.RegisterAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var saved = await context.Accounts.FirstOrDefaultAsync(a => a.Email == "ana.torres@tingogo.pe");
            Assert.NotNull(saved);
            Assert.Equal("75849612", saved!.Dni);
            Assert.Equal("Ana Torres", saved.Name);
            Assert.NotEqual("MiPasswordSecreto123!", saved.PasswordHash);
            Assert.True(BCrypt.Net.BCrypt.Verify("MiPasswordSecreto123!", saved.PasswordHash));
        }

        [Fact]
        public async Task RegisterAsync_WhenRegistered_ShouldSetRegistrationDate()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());
            var before = DateTime.Now.AddSeconds(-5);

            var request = new RegisterRequestDto
            {
                Dni = "88997766",
                Name = "Carlos Silva",
                Email = "carlos.silva@tingogo.pe",
                Password = "Password123!",
                IdRole = 3,
                IdAccountState = 1
            };

            // 2. ACT
            var result = await repository.RegisterAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var saved = await context.Accounts.FirstAsync(a => a.Dni == "88997766");
            Assert.True(saved.RegistrationDate >= before);
        }

        #endregion

        #region 4. UpdateAsync

        [Fact]
        public async Task UpdateAsync_WhenAccountDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            var request = new UpdateUserRequestDto
            {
                IdAccount = 999,
                Dni = "12345678",
                Name = "No Existe",
                Email = "noexiste@tingogo.pe",
                IdRole = 1,
                IdAccountState = 1
            };

            // 2. ACT
            var result = await repository.UpdateAsync(request);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task UpdateAsync_WhenEmailOrDniDuplicatesAnotherAccount_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddRangeAsync(
                new Account
                {
                    IdAccount = 1,
                    Dni = "11111111",
                    Name = "Usuario 1",
                    Email = "u1@tingogo.pe",
                    PasswordHash = "hash1",
                    IdRole = 1,
                    IdAccountState = 1
                },
                new Account
                {
                    IdAccount = 2,
                    Dni = "22222222",
                    Name = "Usuario 2",
                    Email = "u2@tingogo.pe",
                    PasswordHash = "hash2",
                    IdRole = 2,
                    IdAccountState = 1
                }
            );
            await context.SaveChangesAsync();

            var request = new UpdateUserRequestDto
            {
                IdAccount = 2,
                Dni = "22222222",
                Name = "Usuario 2 Editado",
                Email = "u1@tingogo.pe", // Duplica email del usuario 1
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var result = await repository.UpdateAsync(request);

            // 3. ASSERT
            Assert.False(result);
            var u2 = await context.Accounts.FirstAsync(a => a.IdAccount == 2);
            Assert.Equal("u2@tingogo.pe", u2.Email);
        }

        [Fact]
        public async Task UpdateAsync_WhenPasswordIsProvided_ShouldRehashPasswordAndUpdateFields()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            var initialHash = BCrypt.Net.BCrypt.HashPassword("ClaveVieja123!");
            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 1,
                Dni = "12345678",
                Name = "Nombre Viejo",
                Email = "viejo@tingogo.pe",
                PasswordHash = initialHash,
                IdRole = 2,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            var request = new UpdateUserRequestDto
            {
                IdAccount = 1,
                Dni = "12345678",
                Name = "Nombre Nuevo",
                Email = "nuevo@tingogo.pe",
                Password = "ClaveNueva456!",
                IdRole = 1,
                IdAccountState = 2
            };

            // 2. ACT
            var result = await repository.UpdateAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Accounts.FirstAsync(a => a.IdAccount == 1);
            Assert.Equal("Nombre Nuevo", updated.Name);
            Assert.Equal("nuevo@tingogo.pe", updated.Email);
            Assert.Equal(1, updated.IdRole);
            Assert.Equal(2, updated.IdAccountState);
            Assert.True(BCrypt.Net.BCrypt.Verify("ClaveNueva456!", updated.PasswordHash));
        }

        [Fact]
        public async Task UpdateAsync_WhenPasswordIsBlank_ShouldKeepExistingPasswordHash()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            var existingHash = BCrypt.Net.BCrypt.HashPassword("ClaveOriginal123!");
            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 1,
                Dni = "12345678",
                Name = "Nombre Anterior",
                Email = "user@tingogo.pe",
                PasswordHash = existingHash,
                IdRole = 2,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            var request = new UpdateUserRequestDto
            {
                IdAccount = 1,
                Dni = "12345678",
                Name = "Nombre Actualizado",
                Email = "user@tingogo.pe",
                Password = "   ",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var result = await repository.UpdateAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Accounts.FirstAsync(a => a.IdAccount == 1);
            Assert.Equal("Nombre Actualizado", updated.Name);
            Assert.Equal(existingHash, updated.PasswordHash);
        }

        #endregion

        #region 5. DeleteAsync

        [Fact]
        public async Task DeleteAsync_WhenAccountDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var result = await repository.DeleteAsync(999);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteAsync_WhenAccountExists_ShouldRemoveAccountAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 5,
                Dni = "55555555",
                Name = "A Eliminar",
                Email = "eliminar@tingogo.pe",
                PasswordHash = "hash",
                IdRole = 3,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteAsync(5);

            // 3. ASSERT
            Assert.True(result);
            Assert.Null(await context.Accounts.FirstOrDefaultAsync(a => a.IdAccount == 5));
        }

        [Fact]
        public async Task DeleteAsync_WhenDeletingOneAccount_ShouldNotAffectOtherAccounts()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddRangeAsync(
                new Account { IdAccount = 1, Dni = "10000001", Name = "Mantener", Email = "keep@tingogo.pe", PasswordHash = "h1", IdRole = 1, IdAccountState = 1 },
                new Account { IdAccount = 2, Dni = "10000002", Name = "Borrar", Email = "drop@tingogo.pe", PasswordHash = "h2", IdRole = 2, IdAccountState = 1 }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteAsync(2);

            // 3. ASSERT
            Assert.True(result);
            var remaining = await context.Accounts.ToListAsync();
            var kept = Assert.Single(remaining);
            Assert.Equal("Mantener", kept.Name);
        }

        [Fact]
        public async Task DeleteAsync_WhenCalledTwiceForSameId_ShouldReturnFalseOnSecondCall()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 3,
                Dni = "30000003",
                Name = "Temporal",
                Email = "temp@tingogo.pe",
                PasswordHash = "hash",
                IdRole = 2,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var firstDelete = await repository.DeleteAsync(3);
            var secondDelete = await repository.DeleteAsync(3);

            // 3. ASSERT
            Assert.True(firstDelete);
            Assert.False(secondDelete);
        }

        #endregion

        #region 6. GetByIdAsync

        [Fact]
        public async Task GetByIdAsync_WhenAccountDoesNotExist_ShouldReturnNull()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var result = await repository.GetByIdAsync(999);

            // 3. ASSERT
            Assert.Null(result);
        }

        [Fact]
        public async Task GetByIdAsync_WhenAccountExists_ShouldReturnUserDetailsWithRoleAndStateNames()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            var regDate = new DateTime(2026, 11, 15, 10, 30, 0);
            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 7,
                Dni = "70112233",
                Name = "Lucía Mendoza",
                Email = "lucia@tingogo.pe",
                PasswordHash = "hash",
                RegistrationDate = regDate,
                IdRole = 2,
                IdAccountState = 1
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetByIdAsync(7);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(7, result!.IdAccount);
            Assert.Equal("70112233", result.Dni);
            Assert.Equal("Lucía Mendoza", result.Name);
            Assert.Equal("lucia@tingogo.pe", result.Email);
            Assert.Equal(regDate, result.RegistrationDate);
            Assert.Equal("Editor de Contenido", result.RoleName);
            Assert.Equal("Activo", result.StateName);
        }

        [Fact]
        public async Task GetByIdAsync_WhenAccountIsInactive_ShouldReturnInactiveStateName()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddAsync(new Account
            {
                IdAccount = 8,
                Dni = "70998877",
                Name = "Pedro Gómez",
                Email = "pedro@tingogo.pe",
                PasswordHash = "hash",
                IdRole = 3,
                IdAccountState = 2
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetByIdAsync(8);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal("Soporte Técnico", result!.RoleName);
            Assert.Equal("Inactivo", result.StateName);
        }

        [Fact]
        public async Task GetByIdAsync_WhenIdIsZeroOrNegative_ShouldReturnNull()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var result = await repository.GetByIdAsync(0);

            // 3. ASSERT
            Assert.Null(result);
        }

        #endregion

        #region 7. GetPagedUsersAsync

        [Fact]
        public async Task GetPagedUsersAsync_WhenSearchTermMatchesNameEmailOrDni_ShouldReturnMatchingUsers()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddRangeAsync(
                new Account { IdAccount = 1, Dni = "44556677", Name = "Marco Polo", Email = "marco@tingogo.pe", PasswordHash = "h1", RegistrationDate = DateTime.UtcNow, IdRole = 1, IdAccountState = 1 },
                new Account { IdAccount = 2, Dni = "99887766", Name = "Elena Ríos", Email = "elena@tingogo.pe", PasswordHash = "h2", RegistrationDate = DateTime.UtcNow, IdRole = 2, IdAccountState = 1 }
            );
            await context.SaveChangesAsync();

            var filter = new UserFilterRequestDto
            {
                SearchTerm = "  445566  ",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedUsersAsync(filter);

            // 3. ASSERT
            Assert.Equal(1, result.TotalItems);
            var user = Assert.Single(result.Items);
            Assert.Equal("Marco Polo", user.Name);
        }

        [Fact]
        public async Task GetPagedUsersAsync_WhenFilteredByRoleAndState_ShouldReturnMatchingUsers()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddRangeAsync(
                new Account { IdAccount = 1, Dni = "10101010", Name = "Editor Activo", Email = "ea@tingogo.pe", PasswordHash = "h1", RegistrationDate = DateTime.UtcNow, IdRole = 2, IdAccountState = 1 },
                new Account { IdAccount = 2, Dni = "20202020", Name = "Editor Inactivo", Email = "ei@tingogo.pe", PasswordHash = "h2", RegistrationDate = DateTime.UtcNow, IdRole = 2, IdAccountState = 2 },
                new Account { IdAccount = 3, Dni = "30303030", Name = "Admin Activo", Email = "aa@tingogo.pe", PasswordHash = "h3", RegistrationDate = DateTime.UtcNow, IdRole = 1, IdAccountState = 1 }
            );
            await context.SaveChangesAsync();

            var filter = new UserFilterRequestDto
            {
                IdRole = 2,
                IdAccountState = 1,
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedUsersAsync(filter);

            // 3. ASSERT
            Assert.Equal(1, result.TotalItems);
            var user = Assert.Single(result.Items);
            Assert.Equal("Editor Activo", user.Name);
        }

        [Fact]
        public async Task GetPagedUsersAsync_WhenPaginationApplied_ShouldOrderByRegistrationDateDescAndReturnPage()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            for (int i = 1; i <= 5; i++)
            {
                context.Accounts.Add(new Account
                {
                    IdAccount = i,
                    Dni = $"1000000{i}",
                    Name = $"Usuario {i}",
                    Email = $"u{i}@tingogo.pe",
                    PasswordHash = "hash",
                    RegistrationDate = new DateTime(2026, 12, i, 10, 0, 0),
                    IdRole = 1,
                    IdAccountState = 1
                });
            }
            await context.SaveChangesAsync();

            var filter = new UserFilterRequestDto
            {
                PageNumber = 2,
                PageSize = 2
            };

            // 2. ACT
            var result = await repository.GetPagedUsersAsync(filter);

            // 3. ASSERT
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(3, result.TotalPages);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal("Usuario 3", result.Items[0].Name);
            Assert.Equal("Usuario 2", result.Items[1].Name);
        }

        [Fact]
        public async Task GetPagedUsersAsync_WhenNoUsersMatchFilter_ShouldReturnEmptyPagedResult()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            var filter = new UserFilterRequestDto
            {
                SearchTerm = "Inexistente",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedUsersAsync(filter);

            // 3. ASSERT
            Assert.Equal(0, result.TotalItems);
            Assert.Equal(0, result.TotalPages);
            Assert.Empty(result.Items);
        }

        #endregion

        #region 8. GetWorkersPageSummaryAsync

        [Fact]
        public async Task GetWorkersPageSummaryAsync_WhenDatabaseIsEmpty_ShouldReturnZeroCountsAndEmptyCatalogs()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var result = await repository.GetWorkersPageSummaryAsync(CancellationToken.None);

            // 3. ASSERT
            Assert.Equal(0, result.SuperAdminsCount);
            Assert.Equal(0, result.ContentEditorsCount);
            Assert.Equal(0, result.SupportStaffCount);
            Assert.Empty(result.Roles);
            Assert.Empty(result.AccountStates);
        }

        [Fact]
        public async Task GetWorkersPageSummaryAsync_WhenUsersExist_ShouldCountOnlyActiveUsersByRoleName()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            await context.Accounts.AddRangeAsync(
                new Account { IdAccount = 1, Dni = "1", Name = "SA 1", Email = "sa1@tingogo.pe", PasswordHash = "h", IdRole = 1, IdAccountState = 1 },
                new Account { IdAccount = 2, Dni = "2", Name = "SA Inactivo", Email = "sa2@tingogo.pe", PasswordHash = "h", IdRole = 1, IdAccountState = 2 },
                new Account { IdAccount = 3, Dni = "3", Name = "Editor 1", Email = "ed1@tingogo.pe", PasswordHash = "h", IdRole = 2, IdAccountState = 1 },
                new Account { IdAccount = 4, Dni = "4", Name = "Editor 2", Email = "ed2@tingogo.pe", PasswordHash = "h", IdRole = 2, IdAccountState = 1 },
                new Account { IdAccount = 5, Dni = "5", Name = "Soporte 1", Email = "sp1@tingogo.pe", PasswordHash = "h", IdRole = 3, IdAccountState = 1 }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetWorkersPageSummaryAsync(CancellationToken.None);

            // 3. ASSERT
            Assert.Equal(1, result.SuperAdminsCount);
            Assert.Equal(2, result.ContentEditorsCount);
            Assert.Equal(1, result.SupportStaffCount);
        }

        [Fact]
        public async Task GetWorkersPageSummaryAsync_WhenCatalogsExist_ShouldReturnRolesAndAccountStatesLookups()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedCatalogsAsync(context);
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            // 2. ACT
            var result = await repository.GetWorkersPageSummaryAsync(CancellationToken.None);

            // 3. ASSERT
            Assert.Equal(3, result.Roles.Count);
            Assert.Contains(result.Roles, r => r.IdRole == 1 && r.RoleName == "Super Admin");
            Assert.Equal(2, result.AccountStates.Count);
            Assert.Contains(result.AccountStates, s => s.IdAccountState == 1 && s.StateName == "Activo");
        }

        [Fact]
        public async Task GetWorkersPageSummaryAsync_WhenCancellationIsRequested_ShouldThrowOperationCanceledException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new AuthenticationRepository(context, GetJwtConfiguration());

            using var cts = new CancellationTokenSource();
            cts.Cancel();

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                repository.GetWorkersPageSummaryAsync(cts.Token));
        }

        #endregion
    }
}