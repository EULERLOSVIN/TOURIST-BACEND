using Application.DTOs.Places;
using Application.DTOs.Publicity;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Persistence;
using Persistence.Context;
using Persistence.Repositories;

namespace Tests.Persistence.Repositories.UnitTests
{
    public class PublicityRepositoryTest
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

        private async Task SeedBaseDataAsync(ApplicationDbContext context)
        {
            var catRestaurantes = new BusinessCategory { IdBusinessCategory = 1, Name = "Restaurantes" };
            var catHospedaje = new BusinessCategory { IdBusinessCategory = 2, Name = "Hospedaje" };

            var place1 = new Place
            {
                IdPlace = 1,
                Name = "Cueva de las Lechuzas",
                Description = "Atractivo natural en Tingo María",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público"
            };

            var place2 = new Place
            {
                IdPlace = 2,
                Name = "Catarata Honolulu",
                Description = "Caída de agua cristalina",
                Ubication = "Leoncio Prado",
                DestinationState = "Abierto al Público"
            };

            await context.Set<BusinessCategory>().AddRangeAsync(catRestaurantes, catHospedaje);
            await context.Set<Place>().AddRangeAsync(place1, place2);
            await context.SaveChangesAsync();
        }

        #region GetInitialDataAsync

        [Fact]
        public async Task GetInitialDataAsync_WhenDataExists_ShouldReturnCategoriesAnalyticsAndPagedBusinesses()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            var activeBusiness = new Business
            {
                IdBusiness = 10,
                Name = "Restaurante Selva",
                ShortDescription = "Comida regional",
                Address = "Av. Alameda Perú 120",
                WhatsappNumber = "987654321",
                State = true,
                OwnerName = "Carlos Ríos",
                MonthlyFee = 150.00m,
                IdBusinessCategory = 1
            };

            var inactiveBusiness = new Business
            {
                IdBusiness = 11,
                Name = "Hospedaje Paraíso",
                ShortDescription = "Habitaciones confortables",
                Address = "Jr. Callao 450",
                WhatsappNumber = "987654322",
                State = false,
                OwnerName = "María Soto",
                MonthlyFee = 200.00m,
                IdBusinessCategory = 2
            };

            await context.Set<Business>().AddRangeAsync(activeBusiness, inactiveBusiness);
            await context.Set<BusinessPlace>().AddAsync(new BusinessPlace { IdBusiness = 10, IdPlace = 1 });
            await context.SaveChangesAsync();

            var filter = new BusinessFilterRequestDto
            {
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetInitialDataAsync(filter, CancellationToken.None);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result.Categories.Count);
            Assert.Equal("Hospedaje", result.Categories[0].Name);
            Assert.Equal("Restaurantes", result.Categories[1].Name);

            Assert.Equal(2, result.Analytics.TotalSponsors);
            Assert.Equal(1, result.Analytics.ActiveCampaigns);
            Assert.Equal(1, result.Analytics.InactiveCampaigns);
            Assert.Equal(150.00m, result.Analytics.MonthlyRevenueActive);

            Assert.Equal(2, result.Businesses.TotalItems);
            Assert.Equal(2, result.Businesses.Items.Count);
            Assert.Equal("Hospedaje Paraíso", result.Businesses.Items[0].Name);
            Assert.Contains(1, result.Businesses.Items[1].LinkedPlaceIds);
            Assert.Contains("Cueva de las Lechuzas", result.Businesses.Items[1].LinkedPlaceNames);
        }

        [Fact]
        public async Task GetInitialDataAsync_WhenFiltersApplied_ShouldFilterBusinessesAndNormalizeInvalidPaging()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddRangeAsync(
                new Business
                {
                    IdBusiness = 1,
                    Name = "Chifa Central",
                    Address = "Centro",
                    WhatsappNumber = "900111222",
                    State = true,
                    OwnerName = "Luis Chen",
                    MonthlyFee = 100.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 2,
                    Name = "Hostal Sol",
                    Address = "Centro",
                    WhatsappNumber = "900111333",
                    State = true,
                    OwnerName = "Ana Pérez",
                    MonthlyFee = 120.00m,
                    IdBusinessCategory = 2
                }
            );
            await context.SaveChangesAsync();

            var filter = new BusinessFilterRequestDto
            {
                SearchTerm = "  chen  ",
                IdBusinessCategory = 1,
                State = true,
                PageNumber = 0,
                PageSize = 0
            };

            // 2. ACT
            var result = await repository.GetInitialDataAsync(filter, CancellationToken.None);

            // 3. ASSERT
            Assert.Equal(1, result.Businesses.PageNumber);
            Assert.Equal(1, result.Businesses.TotalItems);
            var business = Assert.Single(result.Businesses.Items);
            Assert.Equal("Chifa Central", business.Name);
        }

        #endregion

        #region GetBusinessCategoriesAsync

        [Fact]
        public async Task GetBusinessCategoriesAsync_WhenCategoriesExist_ShouldReturnOrderedCategories()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            context.Set<BusinessCategory>().AddRange(
                new BusinessCategory { IdBusinessCategory = 1, Name = "Transporte" },
                new BusinessCategory { IdBusinessCategory = 2, Name = "Artesanía" }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetBusinessCategoriesAsync(CancellationToken.None);

            // 3. ASSERT
            Assert.Equal(2, result.Count);
            Assert.Equal("Artesanía", result[0].Name);
            Assert.Equal(2, result[0].IdBusinessCategory);
            Assert.Equal("Transporte", result[1].Name);
        }

        [Fact]
        public async Task GetBusinessCategoriesAsync_WhenNoCategoriesExist_ShouldReturnEmptyList()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            // 2. ACT
            var result = await repository.GetBusinessCategoriesAsync(CancellationToken.None);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        #endregion

        #region RegisterBusinessAsync

        [Fact]
        public async Task RegisterBusinessAsync_WhenBase64Provided_ShouldUploadImageSaveBusinessAndLinkValidPlaces()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);

            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync("base64_logo", It.IsAny<string>()))
                .ReturnsAsync("https://cloud.com/logo.png");

            var repository = new PublicityRepository(context, storageServiceMock.Object);

            var request = new RegisterBusinessRequestDto
            {
                Name = "  Café Huallaga  ",
                ShortDescription = "  Café de especialidad  ",
                ImageBase64 = "base64_logo",
                Address = "  Av. Raimondi 300  ",
                WhatsappNumber = "  951234567  ",
                State = true,
                LinkGoogleMaps = "  https://maps.google.com  ",
                OwnerName = "  Jorge Vela  ",
                MonthlyFee = 180.00m,
                IdBusinessCategory = 1,
                PlaceIds = new List<int> { 1, 1, 999, -2 }
            };

            // 2. ACT
            var result = await repository.RegisterBusinessAsync(request);

            // 3. ASSERT
            Assert.True(result);

            var savedBusiness = await context.Set<Business>()
                .FirstOrDefaultAsync(b => b.Name == "Café Huallaga");
            Assert.NotNull(savedBusiness);
            Assert.Equal("Café de especialidad", savedBusiness.ShortDescription);
            Assert.Equal("https://cloud.com/logo.png", savedBusiness.ImageUrl);
            Assert.Equal("Av. Raimondi 300", savedBusiness.Address);
            Assert.Equal("951234567", savedBusiness.WhatsappNumber);
            Assert.Equal("Jorge Vela", savedBusiness.OwnerName);

            var links = await context.Set<BusinessPlace>()
                .Where(bp => bp.IdBusiness == savedBusiness.IdBusiness)
                .ToListAsync();
            var singleLink = Assert.Single(links);
            Assert.Equal(1, singleLink.IdPlace);

            storageServiceMock.Verify(s => s.UploadFileAsync("base64_logo", It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task RegisterBusinessAsync_WhenImageIsHttpUrl_ShouldKeepUrlWithoutUploading()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);

            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            var request = new RegisterBusinessRequestDto
            {
                Name = "Bodega Selva",
                ImageBase64 = "https://cloud.com/existing.jpg",
                WhatsappNumber = "944112233",
                State = true,
                OwnerName = "Rosa Flores",
                MonthlyFee = 90.00m,
                IdBusinessCategory = 1
            };

            // 2. ACT
            var result = await repository.RegisterBusinessAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var savedBusiness = await context.Set<Business>()
                .FirstOrDefaultAsync(b => b.Name == "Bodega Selva");
            Assert.NotNull(savedBusiness);
            Assert.Equal("https://cloud.com/existing.jpg", savedBusiness.ImageUrl);
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task RegisterBusinessAsync_WhenStorageServiceThrows_ShouldRethrowException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);

            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new InvalidOperationException("Fallo al subir imagen"));

            var repository = new PublicityRepository(context, storageServiceMock.Object);

            var request = new RegisterBusinessRequestDto
            {
                Name = "Negocio Error",
                ImageBase64 = "base64_invalida",
                WhatsappNumber = "999888777",
                State = true,
                OwnerName = "Pedro Ruiz",
                MonthlyFee = 100.00m,
                IdBusinessCategory = 1
            };

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<InvalidOperationException>(() => repository.RegisterBusinessAsync(request));
        }

        #endregion

        #region GetPagedBusinessesAsync

        [Fact]
        public async Task GetPagedBusinessesAsync_WhenFilteredBySearchTermAndState_ShouldReturnMatchingBusinesses()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddRangeAsync(
                new Business
                {
                    IdBusiness = 1,
                    Name = "Pizzería Tingo",
                    Address = "Jr. Cayumba 210",
                    WhatsappNumber = "912345678",
                    State = true,
                    OwnerName = "Marco Díaz",
                    MonthlyFee = 110.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 2,
                    Name = "Pizzería Inactiva",
                    Address = "Jr. Cayumba 215",
                    WhatsappNumber = "912345679",
                    State = false,
                    OwnerName = "Marco Díaz",
                    MonthlyFee = 110.00m,
                    IdBusinessCategory = 1
                }
            );
            await context.SaveChangesAsync();

            var filter = new BusinessFilterRequestDto
            {
                SearchTerm = "cayumba",
                State = true,
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedBusinessesAsync(filter);

            // 3. ASSERT
            Assert.Equal(1, result.TotalItems);
            Assert.Equal(1, result.TotalPages);
            var item = Assert.Single(result.Items);
            Assert.Equal("Pizzería Tingo", item.Name);
            Assert.Equal("Restaurantes", item.CategoryName);
        }

        #endregion

        #region UpdateBusinessAsync

        [Fact]
        public async Task UpdateBusinessAsync_WhenBusinessDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            var request = new UpdateBusinessRequestDto
            {
                IdBusiness = 999,
                Name = "Inexistente",
                WhatsappNumber = "900000000",
                OwnerName = "Nadie",
                MonthlyFee = 50.00m,
                IdBusinessCategory = 1
            };

            // 2. ACT
            var result = await repository.UpdateBusinessAsync(request);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task UpdateBusinessAsync_WhenBusinessExists_ShouldUpdateFieldsUploadNewBase64AndReplaceLinks()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);

            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync("nueva_base64", It.IsAny<string>()))
                .ReturnsAsync("https://cloud.com/actualizada.png");

            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddAsync(new Business
            {
                IdBusiness = 5,
                Name = "Nombre Viejo",
                ImageUrl = "https://cloud.com/vieja.png",
                WhatsappNumber = "911111111",
                State = false,
                OwnerName = "Dueño Viejo",
                MonthlyFee = 80.00m,
                IdBusinessCategory = 1
            });
            await context.Set<BusinessPlace>().AddAsync(new BusinessPlace { IdBusiness = 5, IdPlace = 1 });
            await context.SaveChangesAsync();

            var request = new UpdateBusinessRequestDto
            {
                IdBusiness = 5,
                Name = "Nombre Nuevo",
                ShortDescription = "Descripción nueva",
                ImageBase64 = "nueva_base64",
                Address = "Av. Ucayali 500",
                WhatsappNumber = "922222222",
                State = true,
                LinkGoogleMaps = "https://maps.google.com/new",
                OwnerName = "Dueño Nuevo",
                MonthlyFee = 250.00m,
                IdBusinessCategory = 2,
                PlaceIds = new List<int> { 2, 2 }
            };

            // 2. ACT
            var result = await repository.UpdateBusinessAsync(request);

            // 3. ASSERT
            Assert.True(result);

            var updated = await context.Set<Business>().FirstOrDefaultAsync(b => b.IdBusiness == 5);
            Assert.NotNull(updated);
            Assert.Equal("Nombre Nuevo", updated.Name);
            Assert.Equal("https://cloud.com/actualizada.png", updated.ImageUrl);
            Assert.True(updated.State);
            Assert.Equal(250.00m, updated.MonthlyFee);
            Assert.Equal(2, updated.IdBusinessCategory);

            var links = await context.Set<BusinessPlace>().Where(bp => bp.IdBusiness == 5).ToListAsync();
            var singleLink = Assert.Single(links);
            Assert.Equal(2, singleLink.IdPlace);
        }

        #endregion

        #region ToggleBusinessStateAsync

        [Fact]
        public async Task ToggleBusinessStateAsync_WhenBusinessExists_ShouldFlipStateAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddAsync(new Business
            {
                IdBusiness = 7,
                Name = "Agencia Selva",
                WhatsappNumber = "933333333",
                State = true,
                OwnerName = "Mario López",
                MonthlyFee = 140.00m,
                IdBusinessCategory = 1
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.ToggleBusinessStateAsync(7);

            // 3. ASSERT
            Assert.True(result);
            var business = await context.Set<Business>().FirstOrDefaultAsync(b => b.IdBusiness == 7);
            Assert.NotNull(business);
            Assert.False(business.State);
        }

        [Fact]
        public async Task ToggleBusinessStateAsync_WhenBusinessDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            // 2. ACT
            var result = await repository.ToggleBusinessStateAsync(999);

            // 3. ASSERT
            Assert.False(result);
        }

        #endregion

        #region DeleteBusinessAsync

        [Fact]
        public async Task DeleteBusinessAsync_WhenBusinessExists_ShouldRemoveBusinessAndLinksAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddAsync(new Business
            {
                IdBusiness = 8,
                Name = "Negocio a Eliminar",
                WhatsappNumber = "944444444",
                State = true,
                OwnerName = "Sofía Paredes",
                MonthlyFee = 120.00m,
                IdBusinessCategory = 1
            });
            await context.Set<BusinessPlace>().AddAsync(new BusinessPlace { IdBusiness = 8, IdPlace = 1 });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteBusinessAsync(8);

            // 3. ASSERT
            Assert.True(result);
            Assert.Null(await context.Set<Business>().FirstOrDefaultAsync(b => b.IdBusiness == 8));
            Assert.Empty(await context.Set<BusinessPlace>().Where(bp => bp.IdBusiness == 8).ToListAsync());
        }

        [Fact]
        public async Task DeleteBusinessAsync_WhenBusinessDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            // 2. ACT
            var result = await repository.DeleteBusinessAsync(999);

            // 3. ASSERT
            Assert.False(result);
        }

        #endregion

        #region GetPublicityAnalyticsAsync

        [Fact]
        public async Task GetPublicityAnalyticsAsync_WhenBusinessesExist_ShouldCalculateKpisAndCategoryCounts()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddRangeAsync(
                new Business
                {
                    IdBusiness = 1,
                    Name = "Negocio 1",
                    WhatsappNumber = "900000001",
                    State = true,
                    OwnerName = "Dueño 1",
                    MonthlyFee = 100.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 2,
                    Name = "Negocio 2",
                    WhatsappNumber = "900000002",
                    State = true,
                    OwnerName = "Dueño 2",
                    MonthlyFee = 200.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 3,
                    Name = "Negocio 3",
                    WhatsappNumber = "900000003",
                    State = false,
                    OwnerName = "Dueño 3",
                    MonthlyFee = 300.00m,
                    IdBusinessCategory = 1
                }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetPublicityAnalyticsAsync();

            // 3. ASSERT
            Assert.Equal(3, result.TotalSponsors);
            Assert.Equal(2, result.ActiveCampaigns);
            Assert.Equal(1, result.InactiveCampaigns);
            Assert.Equal(300.00m, result.MonthlyRevenueActive);

            var cat1 = Assert.Single(result.ByCategory, c => c.CategoryName == "Restaurantes");
            Assert.Equal(3, cat1.Count);

            var cat2 = Assert.Single(result.ByCategory, c => c.CategoryName == "Hospedaje");
            Assert.Equal(0, cat2.Count);
        }

        #endregion

        #region GetActiveGlobalBusinessesAsync & GetActiveBusinessesByPlaceAsync

        [Fact]
        public async Task GetActiveGlobalBusinessesAsync_WhenCalled_ShouldReturnOnlyActiveBusinessesWithoutLinkedPlaces()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddRangeAsync(
                new Business
                {
                    IdBusiness = 1,
                    Name = "Global Activo",
                    WhatsappNumber = "900100100",
                    State = true,
                    OwnerName = "Dueño Global",
                    MonthlyFee = 100.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 2,
                    Name = "Vinculado a Lugar",
                    WhatsappNumber = "900100101",
                    State = true,
                    OwnerName = "Dueño Lugar",
                    MonthlyFee = 100.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 3,
                    Name = "Global Inactivo",
                    WhatsappNumber = "900100102",
                    State = false,
                    OwnerName = "Dueño Inactivo",
                    MonthlyFee = 100.00m,
                    IdBusinessCategory = 1
                }
            );
            await context.Set<BusinessPlace>().AddAsync(new BusinessPlace { IdBusiness = 2, IdPlace = 1 });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetActiveGlobalBusinessesAsync();

            // 3. ASSERT
            var business = Assert.Single(result);
            Assert.Equal("Global Activo", business.Name);
        }

        [Fact]
        public async Task GetActiveBusinessesByPlaceAsync_WhenCalled_ShouldReturnOnlyActiveBusinessesLinkedToPlace()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<Business>().AddRangeAsync(
                new Business
                {
                    IdBusiness = 1,
                    Name = "Guía Activo Lugar 1",
                    WhatsappNumber = "900200200",
                    State = true,
                    OwnerName = "Guía 1",
                    MonthlyFee = 80.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 2,
                    Name = "Guía Inactivo Lugar 1",
                    WhatsappNumber = "900200201",
                    State = false,
                    OwnerName = "Guía 2",
                    MonthlyFee = 80.00m,
                    IdBusinessCategory = 1
                },
                new Business
                {
                    IdBusiness = 3,
                    Name = "Guía Activo Lugar 2",
                    WhatsappNumber = "900200202",
                    State = true,
                    OwnerName = "Guía 3",
                    MonthlyFee = 80.00m,
                    IdBusinessCategory = 1
                }
            );
            await context.Set<BusinessPlace>().AddRangeAsync(
                new BusinessPlace { IdBusiness = 1, IdPlace = 1 },
                new BusinessPlace { IdBusiness = 2, IdPlace = 1 },
                new BusinessPlace { IdBusiness = 3, IdPlace = 2 }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetActiveBusinessesByPlaceAsync(1);

            // 3. ASSERT
            var business = Assert.Single(result);
            Assert.Equal("Guía Activo Lugar 1", business.Name);
        }

        #endregion

        #region RegisterBusinessCategoryAsync & UpdateBusinessCategoryAsync

        [Fact]
        public async Task RegisterBusinessCategoryAsync_WhenNameIsUnique_ShouldTrimAndSaveAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            var request = new RegisterBusinessCategoryRequestDto
            {
                Name = "  Aventura y Tours  "
            };

            // 2. ACT
            var result = await repository.RegisterBusinessCategoryAsync(request, CancellationToken.None);

            // 3. ASSERT
            Assert.True(result);
            var saved = await context.Set<BusinessCategory>().FirstOrDefaultAsync(c => c.Name == "Aventura y Tours");
            Assert.NotNull(saved);
        }

        [Fact]
        public async Task RegisterBusinessCategoryAsync_WhenNameAlreadyExistsCaseInsensitive_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<BusinessCategory>().AddAsync(new BusinessCategory
            {
                IdBusinessCategory = 1,
                Name = "Restaurantes"
            });
            await context.SaveChangesAsync();

            var request = new RegisterBusinessCategoryRequestDto
            {
                Name = "  restaurantes  "
            };

            // 2. ACT
            var result = await repository.RegisterBusinessCategoryAsync(request, CancellationToken.None);

            // 3. ASSERT
            Assert.False(result);
            Assert.Equal(1, await context.Set<BusinessCategory>().CountAsync());
        }

        [Fact]
        public async Task UpdateBusinessCategoryAsync_WhenCategoryExistsAndNameIsUnique_ShouldUpdateAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            await context.Set<BusinessCategory>().AddAsync(new BusinessCategory
            {
                IdBusinessCategory = 1,
                Name = "Antigua"
            });
            await context.SaveChangesAsync();

            var request = new UpdateBusinessCategoryRequestDto
            {
                IdBusinessCategory = 1,
                Name = "  Nueva Categoría  "
            };

            // 2. ACT
            var result = await repository.UpdateBusinessCategoryAsync(request, CancellationToken.None);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Set<BusinessCategory>().FirstOrDefaultAsync(c => c.IdBusinessCategory == 1);
            Assert.NotNull(updated);
            Assert.Equal("Nueva Categoría", updated.Name);
        }

        [Fact]
        public async Task UpdateBusinessCategoryAsync_WhenNameDuplicatesAnotherCategory_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            context.Set<BusinessCategory>().AddRange(
                new BusinessCategory { IdBusinessCategory = 1, Name = "Categoría A" },
                new BusinessCategory { IdBusinessCategory = 2, Name = "Categoría B" }
            );
            await context.SaveChangesAsync();

            var request = new UpdateBusinessCategoryRequestDto
            {
                IdBusinessCategory = 2,
                Name = "categoría a"
            };

            // 2. ACT
            var result = await repository.UpdateBusinessCategoryAsync(request, CancellationToken.None);

            // 3. ASSERT
            Assert.False(result);
            var cat2 = await context.Set<BusinessCategory>().FirstOrDefaultAsync(c => c.IdBusinessCategory == 2);
            Assert.NotNull(cat2);
            Assert.Equal("Categoría B", cat2.Name);
        }

        [Fact]
        public async Task UpdateBusinessCategoryAsync_WhenCategoryDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PublicityRepository(context, storageServiceMock.Object);

            var request = new UpdateBusinessCategoryRequestDto
            {
                IdBusinessCategory = 999,
                Name = "No Existe"
            };

            // 2. ACT
            var result = await repository.UpdateBusinessCategoryAsync(request, CancellationToken.None);

            // 3. ASSERT
            Assert.False(result);
        }

        #endregion
    }
}