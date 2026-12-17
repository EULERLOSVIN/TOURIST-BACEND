using Application.DTOs.Places;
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
    public class PlaceRepositoryTest
    {
        private ApplicationDbContext GetInMemoryContext()
        {
            // Creamos un contenedor de servicios aislado solo para InMemory
            var serviceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .UseInternalServiceProvider(serviceProvider) // <-- Esto aísla el proveedor de SQL Server
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            return new ApplicationDbContext(options);
        }

        #region GetPlacesCategoriesAsync
        [Fact]
        public async Task GetPlacesCategoriesAsync_WhenCategoriesExist_ShouldReturnCategoriesList()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            context.CategoryOfPlaces.AddRange(new List<CategoryOfPlace>
            {
                new CategoryOfPlace { IdCategoryOfPlace = 1, Name = "Plaza Tingo" },
                new CategoryOfPlace { IdCategoryOfPlace = 2, Name = "Cueva de lechuzas" },
                new CategoryOfPlace { IdCategoryOfPlace = 3, Name = "Catarata Honolulu" }
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetPlacesCategoriesAsync(CancellationToken.None);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(3, result.Count);
            Assert.Contains(result, c => c.IdCategory == 1 && c.CategoryName == "Plaza Tingo");
            Assert.Contains(result, c => c.IdCategory == 2 && c.CategoryName == "Cueva de lechuzas");
            Assert.Contains(result, c => c.IdCategory == 3 && c.CategoryName == "Catarata Honolulu");
        }

        [Fact]
        public async Task GetPlacesCategoriesAsync_WhenNoCategoriesExist_ShouldReturnEmptyList()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT
            var result = await repository.GetPlacesCategoriesAsync(CancellationToken.None);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetPlacesCategoriesAsync_WhenNamesHaveSpecialCharacters_ShouldPreserveExactText()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            context.CategoryOfPlaces.Add(new CategoryOfPlace { IdCategoryOfPlace = 5, Name = "Ríos y Cañones" });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetPlacesCategoriesAsync(CancellationToken.None);

            // 3. ASSERT
            var item = Assert.Single(result);
            Assert.Equal("Ríos y Cañones", item.CategoryName);
        }
        #endregion

        #region RegisterPlaceAsync
        [Fact]
        public async Task RegisterPlaceAsync_WhenDataIsValidAndPublic_ShouldSavePlaceAndChildEntitiesAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync("base64_img_1", It.IsAny<string>()))
                .ReturnsAsync("https://cloud.com/img1.jpg");
            storageServiceMock
                .Setup(s => s.UploadFileAsync("base64_img_2", It.IsAny<string>()))
                .ReturnsAsync("https://cloud.com/img2.jpg");

            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var request = new RegisterPlaceRequestDto
            {
                Title = "Catarata La Bella Durmiente",
                Description = "Atractivo natural en Tingo María",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com/?q=-9.3,76.0",
                Schedule = "08:00 - 17:00",
                PriceAdult = 10.00m,
                PriceChild = 5.00m,
                StateToPublic = true,
                IdCategory = 1,
                Gallery = new List<string> { "base64_img_1", "base64_img_2" },
                Recommendations = "Llevar repelente y calzado antideslizante",
                ActivitiesNames = new List<string> { "Trekking", "Fotografía" }
            };

            // 2. ACT
            var result = await repository.RegisterPlaceAsync(request);

            // 3. ASSERT
            Assert.True(result);

            var savedPlace = await context.Set<Place>().FirstOrDefaultAsync(p => p.Name == "Catarata La Bella Durmiente");
            Assert.NotNull(savedPlace);
            Assert.Equal("Abierto al Público", savedPlace.DestinationState);
            Assert.Equal(10.00m, savedPlace.CostAdult);
            Assert.Equal(5.00m, savedPlace.CostChild);

            var images = await context.Set<ImagePlace>().Where(i => i.IdPlace == savedPlace.IdPlace).ToListAsync();
            Assert.Equal(2, images.Count);
            Assert.Single(images, i => i.IsMain && i.UrlImage == "https://cloud.com/img1.jpg");
            Assert.Single(images, i => !i.IsMain && i.UrlImage == "https://cloud.com/img2.jpg");

            var recommendations = await context.Set<Recommendation>().Where(r => r.IdPlace == savedPlace.IdPlace).ToListAsync();
            Assert.Single(recommendations);
            Assert.Equal("Llevar repelente y calzado antideslizante", recommendations[0].Text);

            var activities = await context.Set<ActivityAbailable>().Where(a => a.IdPlace == savedPlace.IdPlace).ToListAsync();
            Assert.Equal(2, activities.Count);
        }

        [Fact]
        public async Task RegisterPlaceAsync_WhenStateToPublicIsFalse_ShouldSetDestinationStateAsTemporarilyClosed()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var request = new RegisterPlaceRequestDto
            {
                Title = "Cueva de las Pavas",
                Description = "Reserva natural temporalmente cerrada",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com",
                Schedule = "09:00 - 16:00",
                PriceAdult = 8.00m,
                PriceChild = 4.00m,
                StateToPublic = false,
                IdCategory = 2
            };

            // 2. ACT
            var result = await repository.RegisterPlaceAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var savedPlace = await context.Set<Place>().FirstOrDefaultAsync(p => p.Name == "Cueva de las Pavas");
            Assert.NotNull(savedPlace);
            Assert.Equal("Cerrado Temporalmente", savedPlace.DestinationState);
        }

        [Fact]
        public async Task RegisterPlaceAsync_WhenOptionalFieldsAreEmptyOrNull_ShouldSavePlaceWithoutChildRecords()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var request = new RegisterPlaceRequestDto
            {
                Title = "Mirador Jacintillo",
                Description = "Vista del valle",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com",
                Schedule = "Todo el día",
                PriceAdult = 0m,
                PriceChild = 0m,
                StateToPublic = true,
                IdCategory = 3,
                Gallery = new List<string>(),
                Recommendations = "   ",
                ActivitiesNames = null
            };

            // 2. ACT
            var result = await repository.RegisterPlaceAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var savedPlace = await context.Set<Place>().FirstOrDefaultAsync(p => p.Name == "Mirador Jacintillo");
            Assert.NotNull(savedPlace);
            Assert.Empty(await context.Set<ImagePlace>().Where(i => i.IdPlace == savedPlace.IdPlace).ToListAsync());
            Assert.Empty(await context.Set<Recommendation>().Where(r => r.IdPlace == savedPlace.IdPlace).ToListAsync());
            Assert.Empty(await context.Set<ActivityAbailable>().Where(a => a.IdPlace == savedPlace.IdPlace).ToListAsync());
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task RegisterPlaceAsync_WhenStorageServiceThrowsException_ShouldRethrowException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Error al subir imagen a ImgBB"));

            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var request = new RegisterPlaceRequestDto
            {
                Title = "Catarata Santa Carmen",
                Description = "Caída de agua",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com",
                Schedule = "08:00 - 16:00",
                PriceAdult = 6.00m,
                PriceChild = 3.00m,
                StateToPublic = true,
                IdCategory = 1,
                Gallery = new List<string> { "base64_con_error" }
            };

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<HttpRequestException>(() => repository.RegisterPlaceAsync(request));
        }

        [Fact]
        public async Task RegisterPlaceAsync_WhenRequestIsNull_ShouldThrowNullReferenceException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<NullReferenceException>(() => repository.RegisterPlaceAsync(null!));
        }
        #endregion

        #region GetPagedPlacesAsync
        [Fact]
        public async Task GetPagedPlacesAsync_WhenNoFiltersApplied_ShouldReturnPagedPlacesWithChildData()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var place1 = new Place
            {
                Name = "Catarata Honolulu",
                Description = "Caída de agua cristalina",
                Ubication = "Tingo María",
                LinkGoogleMaps = "https://maps.google.com/?q=1",
                BusinessHours = "08:00 - 17:00",
                CostAdult = 10.00m,
                CostChild = 5.00m,
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1,
                ImagePlaces = new List<ImagePlace>
                {
                    new ImagePlace { UrlImage = "https://cloud.com/honolulu1.jpg", IsMain = true }
                },
                Recommendations = new List<Recommendation>
                {
                    new Recommendation { Text = "Llevar bloqueador y agua" }
                },
                ActivityAbailables = new List<ActivityAbailable>
                {
                    new ActivityAbailable { Name = "Baño en poza" },
                    new ActivityAbailable { Name = "Fotografía" }
                }
            };

            var place2 = new Place
            {
                Name = "Cueva de las Lechuzas",
                Description = "Formación rocosa y fauna local",
                Ubication = "Leoncio Prado",
                LinkGoogleMaps = "https://maps.google.com/?q=2",
                BusinessHours = "08:30 - 17:30",
                CostAdult = 12.00m,
                CostChild = 6.00m,
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 2
            };

            await context.Set<Place>().AddRangeAsync(place1, place2);
            await context.SaveChangesAsync();

            var filter = new PlaceFilterRequestDto
            {
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(1, result.PageNumber);
            Assert.Equal(1, result.TotalPages);
            Assert.Equal(2, result.Items.Count);

            // Ordenado alfabéticamente por Name: "Catarata Honolulu" primero, "Cueva de las Lechuzas" segundo
            Assert.Equal("Catarata Honolulu", result.Items[0].Name);
            Assert.Single(result.Items[0].GalleryUrls);
            Assert.Equal("https://cloud.com/honolulu1.jpg", result.Items[0].GalleryUrls[0]);
            Assert.Single(result.Items[0].Recommendations);
            Assert.Equal("Llevar bloqueador y agua", result.Items[0].Recommendations[0]);
            Assert.Equal(2, result.Items[0].Activities.Count);

            Assert.Equal("Cueva de las Lechuzas", result.Items[1].Name);
        }

        [Fact]
        public async Task GetPagedPlacesAsync_WhenSearchTermMatchesNameOrUbication_ShouldReturnMatchingPlaces()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            await context.Set<Place>().AddRangeAsync(
                new Place
                {
                    Name = "Mirador de la Cruz",
                    Description = "Mirador panorámico",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 1
                },
                new Place
                {
                    Name = "Laguna de los Milagros",
                    Description = "Laguna natural",
                    Ubication = "Aucayacu",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 2
                },
                new Place
                {
                    Name = "Parque Principal",
                    Description = "Plaza céntrica",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 3
                }
            );
            await context.SaveChangesAsync();

            var filter = new PlaceFilterRequestDto
            {
                SearchTerm = "  TINGO MARÍA  ",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);
            Assert.All(result.Items, item => Assert.Equal("Tingo María", item.Ubication));
        }

        [Fact]
        public async Task GetPagedPlacesAsync_WhenFilteredByCategoryAndDestinationState_ShouldReturnFilteredPlaces()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            await context.Set<Place>().AddRangeAsync(
                new Place
                {
                    Name = "Catarata Santa Carmen",
                    Description = "Catarata abierta",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 5
                },
                new Place
                {
                    Name = "Catarata Glenda",
                    Description = "Catarata cerrada por temporada",
                    Ubication = "Tingo María",
                    DestinationState = "Cerrado Temporalmente",
                    IdCategoryOfPlace = 5
                },
                new Place
                {
                    Name = "Cueva de las Pavas",
                    Description = "Cueva abierta",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 8
                }
            );
            await context.SaveChangesAsync();

            var filter = new PlaceFilterRequestDto
            {
                IdCategoryOfPlace = 5,
                DestinationState = "Abierto al Público",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.Equal(1, result.TotalItems);
            Assert.Equal(1, result.TotalPages);
            var place = Assert.Single(result.Items);
            Assert.Equal("Catarata Santa Carmen", place.Name);
            Assert.Equal(5, place.IdCategoryOfPlace);
            Assert.Equal("Abierto al Público", place.DestinationState);
        }

        [Fact]
        public async Task GetPagedPlacesAsync_WhenPaginationIsApplied_ShouldReturnRequestedPageAndTotalPages()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var names = new[] { "Lugar E", "Lugar A", "Lugar D", "Lugar B", "Lugar C" };
            foreach (var name in names)
            {
                context.Set<Place>().Add(new Place
                {
                    Name = name,
                    Description = "Descripción de prueba",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 1
                });
            }
            await context.SaveChangesAsync();

            var filter = new PlaceFilterRequestDto
            {
                PageNumber = 2,
                PageSize = 2
            };

            // 2. ACT
            var result = await repository.GetPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(3, result.TotalPages); // Ceiling(5 / 2) = 3
            Assert.Equal(2, result.Items.Count);
            Assert.Equal("Lugar C", result.Items[0].Name); // Ordenados: A, B, [C, D], E
            Assert.Equal("Lugar D", result.Items[1].Name);
        }

        [Fact]
        public async Task GetPagedPlacesAsync_WhenNoPlacesMatchFilter_ShouldReturnEmptyPagedResult()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            await context.Set<Place>().AddAsync(new Place
            {
                Name = "Plaza de Armas",
                Description = "Plaza principal",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            });
            await context.SaveChangesAsync();

            var filter = new PlaceFilterRequestDto
            {
                SearchTerm = "NoExisteEnNingunLado",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(0, result.TotalItems);
            Assert.Equal(0, result.TotalPages);
            Assert.Empty(result.Items);
        }

        [Fact]
        public async Task GetPagedPlacesAsync_WhenFilterIsNull_ShouldThrowNullReferenceException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<NullReferenceException>(() => repository.GetPagedPlacesAsync(null!));
        }
        #endregion

        #region GetTouristPagedPlacesAsync
        [Fact]
        public async Task GetTouristPagedPlacesAsync_WhenPlacesExist_ShouldReturnOnlyOpenPlacesWithFullDetails()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            context.CategoryOfPlaces.Add(new CategoryOfPlace
            {
                IdCategoryOfPlace = 1,
                Name = "Cataratas"
            });

            var openPlace = new Place
            {
                Name = "Catarata Honolulu",
                Description = "Caída de agua cristalina",
                Ubication = "Tingo María",
                LinkGoogleMaps = "https://maps.google.com/?q=1",
                BusinessHours = "08:00 - 17:00",
                CostAdult = 10.00m,
                CostChild = 5.00m,
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1,
                ImagePlaces = new List<ImagePlace>
                {
                    new ImagePlace { UrlImage = "https://cloud.com/honolulu1.jpg", IsMain = true }
                },
                Recommendations = new List<Recommendation>
                {
                    new Recommendation { Text = "Llevar ropa de cambio" }
                },
                ActivityAbailables = new List<ActivityAbailable>
                {
                    new ActivityAbailable { Name = "Trekking" }
                },
                Comments = new List<Comment>
                {
            new Comment
            {
                IdComment = 10,
                NameUser = "Carlos",
                Qualification = 5,
                Comment1 = "Excelente lugar",
                IdCommentState = 1,
                CreationDate = DateTime.Now
            }
            }
            };

            var closedPlace = new Place
            {
                Name = "Catarata Cerrada",
                Description = "En mantenimiento",
                Ubication = "Tingo María",
                DestinationState = "Cerrado Temporalmente",
                IdCategoryOfPlace = 1
            };

            await context.Set<Place>().AddRangeAsync(openPlace, closedPlace);
            await context.SaveChangesAsync();

            var filter = new TouristPlaceFilterRequestDto
            {
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetTouristPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(1, result.TotalItems);
            Assert.Equal(1, result.TotalPages);

            var item = Assert.Single(result.Items);
            Assert.Equal("Catarata Honolulu", item.Name);
            Assert.Equal("Cataratas", item.CategoryName);
            Assert.Single(item.GalleryUrls);
            Assert.Equal("https://cloud.com/honolulu1.jpg", item.GalleryUrls[0]);
            Assert.Single(item.Recommendations);
            Assert.Equal("Llevar ropa de cambio", item.Recommendations[0]);
            Assert.Single(item.Activities);
            Assert.Equal("Trekking", item.Activities[0]);

            var comment = Assert.Single(item.Comments);
            Assert.Equal(10, comment.IdComment);
            Assert.Equal("Carlos", comment.NameUser);
            Assert.Equal(5, comment.Qualification);
            Assert.Equal("Excelente lugar", comment.CommentText);
        }

        [Fact]
        public async Task GetTouristPagedPlacesAsync_WhenCategoryDoesNotExist_ShouldSetCategoryNameAsGeneral()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            await context.Set<Place>().AddAsync(new Place
            {
                Name = "Mirador Jacintillo",
                Description = "Vista panorámica del valle",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 999 // Categoría no registrada en CategoryOfPlaces
            });
            await context.SaveChangesAsync();

            var filter = new TouristPlaceFilterRequestDto
            {
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetTouristPagedPlacesAsync(filter);

            // 3. ASSERT
            var item = Assert.Single(result.Items);
            Assert.Equal("General", item.CategoryName);
        }

        [Fact]
        public async Task GetTouristPagedPlacesAsync_WhenSearchTermMatchesNameOrUbication_ShouldReturnMatchingOpenPlaces()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            await context.Set<Place>().AddRangeAsync(
                new Place
                {
                    Name = "Cueva de las Lechuzas",
                    Description = "Cueva famosa",
                    Ubication = "Leoncio Prado",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 1
                },
                new Place
                {
                    Name = "Parque Nacional",
                    Description = "Área protegida",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 1
                },
                new Place
                {
                    Name = "Cueva Cerrada",
                    Description = "No disponible",
                    Ubication = "Tingo María",
                    DestinationState = "Cerrado Temporalmente",
                    IdCategoryOfPlace = 1
                }
            );
            await context.SaveChangesAsync();

            var filter = new TouristPlaceFilterRequestDto
            {
                SearchTerm = "  CUEVA  ",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetTouristPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.Equal(1, result.TotalItems);
            var item = Assert.Single(result.Items);
            Assert.Equal("Cueva de las Lechuzas", item.Name);
        }

        [Fact]
        public async Task GetTouristPagedPlacesAsync_WhenFilteredByCategory_ShouldReturnOnlyPlacesInThatCategory()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            await context.Set<Place>().AddRangeAsync(
                new Place
                {
                    Name = "Catarata Santa Carmen",
                    Description = "Caída de agua",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 3
                },
                new Place
                {
                    Name = "Cueva de las Pavas",
                    Description = "Atractivo rocoso",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 7
                }
            );
            await context.SaveChangesAsync();

            var filter = new TouristPlaceFilterRequestDto
            {
                IdCategoryOfPlace = 3,
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetTouristPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.Equal(1, result.TotalItems);
            var item = Assert.Single(result.Items);
            Assert.Equal("Catarata Santa Carmen", item.Name);
            Assert.Equal(3, item.IdCategoryOfPlace);
        }

        [Fact]
        public async Task GetTouristPagedPlacesAsync_WhenPaginationIsApplied_ShouldReturnRequestedPageAndTotalPages()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var names = new[] { "Lugar E", "Lugar A", "Lugar D", "Lugar B", "Lugar C" };
            foreach (var name in names)
            {
                context.Set<Place>().Add(new Place
                {
                    Name = name,
                    Description = "Descripción de prueba",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público",
                    IdCategoryOfPlace = 1
                });
            }
            await context.SaveChangesAsync();

            var filter = new TouristPlaceFilterRequestDto
            {
                PageNumber = 2,
                PageSize = 2
            };

            // 2. ACT
            var result = await repository.GetTouristPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(3, result.TotalPages);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal("Lugar C", result.Items[0].Name);
            Assert.Equal("Lugar D", result.Items[1].Name);
        }

        [Fact]
        public async Task GetTouristPagedPlacesAsync_WhenNoOpenPlacesMatchFilter_ShouldReturnEmptyPagedResult()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            await context.Set<Place>().AddAsync(new Place
            {
                Name = "Lugar Cerrado",
                Description = "No visible para turistas",
                Ubication = "Tingo María",
                DestinationState = "Cerrado Temporalmente",
                IdCategoryOfPlace = 1
            });
            await context.SaveChangesAsync();

            var filter = new TouristPlaceFilterRequestDto
            {
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetTouristPagedPlacesAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(0, result.TotalItems);
            Assert.Equal(0, result.TotalPages);
            Assert.Empty(result.Items);
        }

        [Fact]
        public async Task GetTouristPagedPlacesAsync_WhenFilterIsNull_ShouldThrowNullReferenceException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<NullReferenceException>(() => repository.GetTouristPagedPlacesAsync(null!));
        }

        #endregion

        #region UpdatePlaceAsync
        [Fact]
        public async Task UpdatePlaceAsync_WhenPlaceDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var request = new UpdatePlaceRequestDto
            {
                IdPlace = 999,
                Title = "Lugar Inexistente",
                Description = "No existe en BD",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com",
                Schedule = "08:00 - 17:00",
                PriceAdult = 10.00m,
                PriceChild = 5.00m,
                StateToPublic = true,
                IdCategory = 1
            };

            // 2. ACT
            var result = await repository.UpdatePlaceAsync(request);

            // 3. ASSERT
            Assert.False(result);
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task UpdatePlaceAsync_WhenDataIsValid_ShouldUpdatePlaceReplaceChildrenAndUploadOnlyNewBase64Images()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync("base64_nueva_foto", It.IsAny<string>()))
                .ReturnsAsync("https://cloud.com/nueva_foto.jpg");

            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var existingPlace = new Place
            {
                Name = "Nombre Anterior",
                Description = "Descripción anterior",
                Ubication = "Tingo María",
                LinkGoogleMaps = "https://maps.google.com/?q=old",
                BusinessHours = "08:00 - 15:00",
                CostAdult = 5.00m,
                CostChild = 2.00m,
                DestinationState = "Cerrado Temporalmente",
                IdCategoryOfPlace = 1
            };

            await context.Set<Place>().AddAsync(existingPlace);
            await context.SaveChangesAsync();

            context.Set<ImagePlace>().AddRange(
                new ImagePlace { IdPlace = existingPlace.IdPlace, UrlImage = "https://cloud.com/vieja.jpg", IsMain = true }
            );
            context.Set<Recommendation>().Add(
                new Recommendation { IdPlace = existingPlace.IdPlace, Text = "Recomendación vieja" }
            );
            context.Set<ActivityAbailable>().Add(
                new ActivityAbailable { IdPlace = existingPlace.IdPlace, Name = "Actividad vieja" }
            );
            await context.SaveChangesAsync();

            var request = new UpdatePlaceRequestDto
            {
                IdPlace = existingPlace.IdPlace,
                Title = "Catarata La Bella Durmiente",
                Description = "Descripción actualizada",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com/?q=new",
                Schedule = "08:00 - 18:00",
                PriceAdult = 12.00m,
                PriceChild = 6.00m,
                StateToPublic = true,
                IdCategory = 2,
                Gallery = new List<string>
        {
            "https://cloud.com/existente.jpg",
            "base64_nueva_foto"
        },
                Recommendations = "Llevar calzado de trekking",
                ActivitiesNames = new List<string> { "Caminata", "Avistamiento" }
            };

            // 2. ACT
            var result = await repository.UpdatePlaceAsync(request);

            // 3. ASSERT
            Assert.True(result);

            var updatedPlace = await context.Set<Place>().FirstOrDefaultAsync(p => p.IdPlace == existingPlace.IdPlace);
            Assert.NotNull(updatedPlace);
            Assert.Equal("Catarata La Bella Durmiente", updatedPlace.Name);
            Assert.Equal("Descripción actualizada", updatedPlace.Description);
            Assert.Equal(12.00m, updatedPlace.CostAdult);
            Assert.Equal(6.00m, updatedPlace.CostChild);
            Assert.Equal("Abierto al Público", updatedPlace.DestinationState);
            Assert.Equal(2, updatedPlace.IdCategoryOfPlace);

            var images = await context.Set<ImagePlace>().Where(i => i.IdPlace == existingPlace.IdPlace).ToListAsync();
            Assert.Equal(2, images.Count);
            Assert.Single(images, i => i.UrlImage == "https://cloud.com/existente.jpg" && i.IsMain);
            Assert.Single(images, i => i.UrlImage == "https://cloud.com/nueva_foto.jpg" && !i.IsMain);
            Assert.DoesNotContain(images, i => i.UrlImage == "https://cloud.com/vieja.jpg");

            var recommendations = await context.Set<Recommendation>().Where(r => r.IdPlace == existingPlace.IdPlace).ToListAsync();
            var rec = Assert.Single(recommendations);
            Assert.Equal("Llevar calzado de trekking", rec.Text);

            var activities = await context.Set<ActivityAbailable>().Where(a => a.IdPlace == existingPlace.IdPlace).ToListAsync();
            Assert.Equal(2, activities.Count);
            Assert.Contains(activities, a => a.Name == "Caminata");
            Assert.Contains(activities, a => a.Name == "Avistamiento");

            storageServiceMock.Verify(s => s.UploadFileAsync("base64_nueva_foto", It.IsAny<string>()), Times.Once);
            storageServiceMock.Verify(s => s.UploadFileAsync("https://cloud.com/existente.jpg", It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task UpdatePlaceAsync_WhenStateToPublicIsFalseAndChildrenAreEmpty_ShouldClosePlaceAndRemoveOldChildren()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var existingPlace = new Place
            {
                Name = "Cueva de las Lechuzas",
                Description = "Atractivo abierto",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            };

            await context.Set<Place>().AddAsync(existingPlace);
            await context.SaveChangesAsync();

            context.Set<ImagePlace>().Add(new ImagePlace { IdPlace = existingPlace.IdPlace, UrlImage = "https://cloud.com/img.jpg", IsMain = true });
            context.Set<Recommendation>().Add(new Recommendation { IdPlace = existingPlace.IdPlace, Text = "Usar linterna" });
            context.Set<ActivityAbailable>().Add(new ActivityAbailable { IdPlace = existingPlace.IdPlace, Name = "Espeleología" });
            await context.SaveChangesAsync();

            var request = new UpdatePlaceRequestDto
            {
                IdPlace = existingPlace.IdPlace,
                Title = "Cueva de las Lechuzas",
                Description = "Temporalmente cerrada por mantenimiento",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com",
                Schedule = "08:00 - 17:00",
                PriceAdult = 10.00m,
                PriceChild = 5.00m,
                StateToPublic = false,
                IdCategory = 1,
                Gallery = null,
                Recommendations = "",
                ActivitiesNames = new List<string>()
            };

            // 2. ACT
            var result = await repository.UpdatePlaceAsync(request);

            // 3. ASSERT
            Assert.True(result);

            var updatedPlace = await context.Set<Place>().FirstOrDefaultAsync(p => p.IdPlace == existingPlace.IdPlace);
            Assert.NotNull(updatedPlace);
            Assert.Equal("Cerrado Temporalmente", updatedPlace.DestinationState);

            Assert.Empty(await context.Set<ImagePlace>().Where(i => i.IdPlace == existingPlace.IdPlace).ToListAsync());
            Assert.Empty(await context.Set<Recommendation>().Where(r => r.IdPlace == existingPlace.IdPlace).ToListAsync());
            Assert.Empty(await context.Set<ActivityAbailable>().Where(a => a.IdPlace == existingPlace.IdPlace).ToListAsync());
        }

        [Fact]
        public async Task UpdatePlaceAsync_WhenStorageServiceThrowsException_ShouldRethrowException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Fallo en servicio de almacenamiento"));

            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var existingPlace = new Place
            {
                Name = "Mirador de la Cruz",
                Description = "Mirador",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            };

            await context.Set<Place>().AddAsync(existingPlace);
            await context.SaveChangesAsync();

            var request = new UpdatePlaceRequestDto
            {
                IdPlace = existingPlace.IdPlace,
                Title = "Mirador de la Cruz",
                Description = "Mirador actualizado",
                City = "Tingo María",
                GoogleMapsLink = "https://maps.google.com",
                Schedule = "08:00 - 17:00",
                PriceAdult = 5.00m,
                PriceChild = 2.00m,
                StateToPublic = true,
                IdCategory = 1,
                Gallery = new List<string> { "base64_fallida" }
            };

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<HttpRequestException>(() => repository.UpdatePlaceAsync(request));
        }

        [Fact]
        public async Task UpdatePlaceAsync_WhenRequestIsNull_ShouldThrowInvalidOperationException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT & 3. ASSERT
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.UpdatePlaceAsync(null!));

            Assert.IsType<NullReferenceException>(exception.InnerException);
        }
        #endregion

        #region DeletePlaceAsync
        [Fact]
        public async Task DeletePlaceAsync_WhenPlaceDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT
            var result = await repository.DeletePlaceAsync(999);

            // 3. ASSERT
            Assert.False(result);
            Assert.Empty(await context.Set<Place>().ToListAsync());
        }
        [Fact]
        public async Task DeletePlaceAsync_WhenPlaceExistsWithoutChildren_ShouldDeletePlaceAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var place = new Place
            {
                Name = "Mirador de la Cruz",
                Description = "Vista panorámica",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            };

            await context.Set<Place>().AddAsync(place);
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeletePlaceAsync(place.IdPlace);

            // 3. ASSERT
            Assert.True(result);
            var deletedPlace = await context.Set<Place>().FirstOrDefaultAsync(p => p.IdPlace == place.IdPlace);
            Assert.Null(deletedPlace);
        }

        [Fact]
        public async Task DeletePlaceAsync_WhenPlaceHasChildEntities_ShouldDeletePlaceAndAllItsChildren()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var targetPlace = new Place
            {
                Name = "Catarata Honolulu",
                Description = "Atractivo con actividades e imágenes",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            };

            var otherPlace = new Place
            {
                Name = "Cueva de las Lechuzas",
                Description = "Debe permanecer intacto",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 2
            };

            await context.Set<Place>().AddRangeAsync(targetPlace, otherPlace);
            await context.SaveChangesAsync();

            context.Set<ImagePlace>().AddRange(
                new ImagePlace { IdPlace = targetPlace.IdPlace, UrlImage = "https://cloud.com/target.jpg", IsMain = true },
                new ImagePlace { IdPlace = otherPlace.IdPlace, UrlImage = "https://cloud.com/other.jpg", IsMain = true }
            );
            context.Set<Recommendation>().AddRange(
                new Recommendation { IdPlace = targetPlace.IdPlace, Text = "Llevar repelente" },
                new Recommendation { IdPlace = otherPlace.IdPlace, Text = "Llevar linterna" }
            );
            context.Set<ActivityAbailable>().AddRange(
                new ActivityAbailable { IdPlace = targetPlace.IdPlace, Name = "Baño en poza" },
                new ActivityAbailable { IdPlace = otherPlace.IdPlace, Name = "Caminata" }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeletePlaceAsync(targetPlace.IdPlace);

            // 3. ASSERT
            Assert.True(result);

            Assert.Null(await context.Set<Place>().FirstOrDefaultAsync(p => p.IdPlace == targetPlace.IdPlace));
            Assert.Empty(await context.Set<ImagePlace>().Where(i => i.IdPlace == targetPlace.IdPlace).ToListAsync());
            Assert.Empty(await context.Set<Recommendation>().Where(r => r.IdPlace == targetPlace.IdPlace).ToListAsync());
            Assert.Empty(await context.Set<ActivityAbailable>().Where(a => a.IdPlace == targetPlace.IdPlace).ToListAsync());

            // El otro lugar y sus hijos siguen existiendo
            Assert.NotNull(await context.Set<Place>().FirstOrDefaultAsync(p => p.IdPlace == otherPlace.IdPlace));
            Assert.Single(await context.Set<ImagePlace>().Where(i => i.IdPlace == otherPlace.IdPlace).ToListAsync());
            Assert.Single(await context.Set<Recommendation>().Where(r => r.IdPlace == otherPlace.IdPlace).ToListAsync());
            Assert.Single(await context.Set<ActivityAbailable>().Where(a => a.IdPlace == otherPlace.IdPlace).ToListAsync());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task DeletePlaceAsync_WhenIdIsZeroOrNegative_ShouldReturnFalse(int invalidId)
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT
            var result = await repository.DeletePlaceAsync(invalidId);

            // 3. ASSERT
            Assert.False(result);
        }
        #endregion

        #region AddPlaceCommentAsync
        [Fact]
        public async Task AddPlaceCommentAsync_WhenDataIsValid_ShouldSaveCommentWithExpectedDefaultsAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var place = new Place
            {
                Name = "Catarata Honolulu",
                Description = "Caída de agua cristalina",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            };
            await context.Set<Place>().AddAsync(place);
            await context.SaveChangesAsync();

            var beforeAdd = DateTime.Now;
            var request = new AddCommentRequestDto
            {
                IdPlace = place.IdPlace,
                NameUser = "María López",
                Qualification = 5,
                Comment = "Muy recomendado para visitar en familia"
            };

            // 2. ACT
            var result = await repository.AddPlaceCommentAsync(request);

            // 3. ASSERT
            Assert.True(result);

            var savedComment = await context.Set<Comment>().FirstOrDefaultAsync(c => c.IdPlace == place.IdPlace);
            Assert.NotNull(savedComment);
            Assert.Equal("María López", savedComment.NameUser);
            Assert.Equal(5, savedComment.Qualification);
            Assert.Equal(1, savedComment.IdCommentState);
            Assert.True(savedComment.CreationDate >= beforeAdd);

            var commentTextProp = savedComment.GetType().GetProperty("Comment1") ?? savedComment.GetType().GetProperty("Comment");
            Assert.NotNull(commentTextProp);
            Assert.Equal("Muy recomendado para visitar en familia", commentTextProp!.GetValue(savedComment));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AddPlaceCommentAsync_WhenNameUserIsNullOrWhiteSpace_ShouldAssignAnonymousTourist(string? nameUser)
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var place = new Place
            {
                Name = "Cueva de las Lechuzas",
                Description = "Atractivo natural",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            };
            await context.Set<Place>().AddAsync(place);
            await context.SaveChangesAsync();

            var request = new AddCommentRequestDto
            {
                IdPlace = place.IdPlace,
                NameUser = nameUser!,
                Qualification = 4,
                Comment = "Buen recorrido"
            };

            // 2. ACT
            var result = await repository.AddPlaceCommentAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var savedComment = await context.Set<Comment>().FirstOrDefaultAsync(c => c.IdPlace == place.IdPlace);
            Assert.NotNull(savedComment);
            Assert.Equal("Turista Anónimo", savedComment.NameUser);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(-3, 1)]
        [InlineData(6, 5)]
        [InlineData(10, 5)]
        public async Task AddPlaceCommentAsync_WhenQualificationIsOutOfRange_ShouldClampBetweenOneAndFive(
    int inputQualification,
    int expectedQualification)
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            var place = new Place
            {
                Name = "Mirador de la Cruz",
                Description = "Vista panorámica",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público",
                IdCategoryOfPlace = 1
            };
            await context.Set<Place>().AddAsync(place);
            await context.SaveChangesAsync();

            var request = new AddCommentRequestDto
            {
                IdPlace = place.IdPlace,
                NameUser = "Carlos",
                Qualification = inputQualification,
                Comment = "Comentario de prueba"
            };

            // 2. ACT
            var result = await repository.AddPlaceCommentAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var savedComment = await context.Set<Comment>().FirstOrDefaultAsync(c => c.IdPlace == place.IdPlace);
            Assert.NotNull(savedComment);
            Assert.Equal(expectedQualification, savedComment.Qualification);
        }

        [Fact]
        public async Task AddPlaceCommentAsync_WhenRequestIsNull_ShouldThrowNullReferenceException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new PlaceRepository(context, storageServiceMock.Object);

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<NullReferenceException>(() => repository.AddPlaceCommentAsync(null!));
        }
        #endregion
    }
}