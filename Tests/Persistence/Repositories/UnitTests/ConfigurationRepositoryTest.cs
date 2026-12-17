using Application.DTOs.Configuration;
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
    public class ConfigurationRepositoryTest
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

        #region 1. GetSystemConfigAsync

        [Fact]
        public async Task GetSystemConfigAsync_WhenTableIsEmpty_ShouldReturnDefaultTingoMariaConfig()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            // 2. ACT
            var result = await repository.GetSystemConfigAsync();

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(0, result.IdSystemConfig);
            Assert.Equal("Descubre la magia de Tingo María", result.TitleMain);
            Assert.Equal("Explora cataratas misteriosas, cuevas ancestrales y vive la aventura en la selva peruana.", result.Subtitle);
            Assert.Equal(string.Empty, result.UrlImageMain);
            Assert.Equal(string.Empty, result.UrlLoginImage);
        }

        [Fact]
        public async Task GetSystemConfigAsync_WhenConfigExistsWithUrls_ShouldMapPropertiesToDto()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            await context.Set<SystemConfig>().AddAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "TingoGo Oficial",
                Subtitle = "Turismo en la selva alta",
                UrlImageMain = "https://cloud.com/hero.jpg",
                UrlLoginImage = "https://cloud.com/login.jpg"
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetSystemConfigAsync();

            // 3. ASSERT
            Assert.Equal(1, result.IdSystemConfig);
            Assert.Equal("TingoGo Oficial", result.TitleMain);
            Assert.Equal("Turismo en la selva alta", result.Subtitle);
            Assert.Equal("https://cloud.com/hero.jpg", result.UrlImageMain);
            Assert.Equal("https://cloud.com/login.jpg", result.UrlLoginImage);
        }

        [Fact]
        public async Task GetSystemConfigAsync_WhenImageUrlsAreNull_ShouldDefaultUrlsToEmptyStrings()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            await context.Set<SystemConfig>().AddAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "Portada",
                Subtitle = "Subtítulo",
                UrlImageMain = null,
                UrlLoginImage = null
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetSystemConfigAsync();

            // 3. ASSERT
            Assert.Equal(string.Empty, result.UrlImageMain);
            Assert.Equal(string.Empty, result.UrlLoginImage);
        }

        [Fact]
        public async Task GetSystemConfigAsync_WhenCalled_ShouldNotInvokeStorageService()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            // 2. ACT
            await repository.GetSystemConfigAsync();

            // 3. ASSERT
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        #endregion

        #region 2. SaveHeroConfigAsync

        [Fact]
        public async Task SaveHeroConfigAsync_WhenTableIsEmptyAndBase64Provided_ShouldUploadImageAndInsertNewConfig()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync("base64_hero_img", "tingogo_hero_banner"))
                .ReturnsAsync("https://cloud.com/tingogo_hero_banner.jpg");

            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            var request = new SaveHeroConfigDto
            {
                TitleMain = "Cataratas y Cuevas",
                Subtitle = "Conoce Tingo María",
                ImageMainBase64OrUrl = "base64_hero_img"
            };

            // 2. ACT
            var result = await repository.SaveHeroConfigAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var saved = await context.Set<SystemConfig>().FirstOrDefaultAsync();
            Assert.NotNull(saved);
            Assert.Equal("Cataratas y Cuevas", saved!.TitleMain);
            Assert.Equal("Conoce Tingo María", saved.Subtitle);
            Assert.Equal("https://cloud.com/tingogo_hero_banner.jpg", saved.UrlImageMain);
            Assert.Equal(string.Empty, saved.UrlLoginImage);
            storageServiceMock.Verify(s => s.UploadFileAsync("base64_hero_img", "tingogo_hero_banner"), Times.Once);
        }

        [Fact]
        public async Task SaveHeroConfigAsync_WhenHttpUrlProvided_ShouldKeepUrlWithoutUploadingImage()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            await context.Set<SystemConfig>().AddAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "Título Anterior",
                Subtitle = "Subtítulo Anterior",
                UrlImageMain = "https://cloud.com/old_hero.jpg",
                UrlLoginImage = "https://cloud.com/login.jpg"
            });
            await context.SaveChangesAsync();

            var request = new SaveHeroConfigDto
            {
                TitleMain = "Título Actualizado",
                Subtitle = "Subtítulo Actualizado",
                ImageMainBase64OrUrl = "https://cloud.com/existing_hero.jpg"
            };

            // 2. ACT
            var result = await repository.SaveHeroConfigAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Set<SystemConfig>().FirstAsync();
            Assert.Equal("Título Actualizado", updated.TitleMain);
            Assert.Equal("Subtítulo Actualizado", updated.Subtitle);
            Assert.Equal("https://cloud.com/existing_hero.jpg", updated.UrlImageMain);
            Assert.Equal("https://cloud.com/login.jpg", updated.UrlLoginImage);
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task SaveHeroConfigAsync_WhenImageInputIsBlank_ShouldPreserveExistingHeroImageUrl()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            await context.Set<SystemConfig>().AddAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "Título",
                Subtitle = "Subtítulo",
                UrlImageMain = "https://cloud.com/keep_hero.jpg",
                UrlLoginImage = string.Empty
            });
            await context.SaveChangesAsync();

            var request = new SaveHeroConfigDto
            {
                TitleMain = "Nuevo Título",
                Subtitle = "Nuevo Subtítulo",
                ImageMainBase64OrUrl = "   "
            };

            // 2. ACT
            var result = await repository.SaveHeroConfigAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Set<SystemConfig>().FirstAsync();
            Assert.Equal("Nuevo Título", updated.TitleMain);
            Assert.Equal("https://cloud.com/keep_hero.jpg", updated.UrlImageMain);
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task SaveHeroConfigAsync_WhenStorageServiceThrows_ShouldPropagateException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Error de conexión con ImgBB"));

            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            var request = new SaveHeroConfigDto
            {
                TitleMain = "Portada",
                Subtitle = "Subtítulo",
                ImageMainBase64OrUrl = "base64_con_error"
            };

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<HttpRequestException>(() => repository.SaveHeroConfigAsync(request));
        }

        #endregion

        #region 3. SaveLoginBgConfigAsync

        [Fact]
        public async Task SaveLoginBgConfigAsync_WhenTableIsEmptyAndBase64Provided_ShouldUploadImageAndInsertWithDefaultTexts()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync("base64_login_bg", "tingogo_login_bg"))
                .ReturnsAsync("https://cloud.com/tingogo_login_bg.jpg");

            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            var request = new SaveLoginBgConfigDto
            {
                ImageLoginBase64OrUrl = "base64_login_bg"
            };

            // 2. ACT
            var result = await repository.SaveLoginBgConfigAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var saved = await context.Set<SystemConfig>().FirstOrDefaultAsync();
            Assert.NotNull(saved);
            Assert.Equal("Descubre la magia de Tingo María", saved!.TitleMain);
            Assert.Equal("Explora cataratas misteriosas, cuevas ancestrales y vive la aventura en la selva peruana.", saved.Subtitle);
            Assert.Equal(string.Empty, saved.UrlImageMain);
            Assert.Equal("https://cloud.com/tingogo_login_bg.jpg", saved.UrlLoginImage);
            storageServiceMock.Verify(s => s.UploadFileAsync("base64_login_bg", "tingogo_login_bg"), Times.Once);
        }

        [Fact]
        public async Task SaveLoginBgConfigAsync_WhenConfigExistsAndHttpUrlProvided_ShouldUpdateLoginImageWithoutTouchingHero()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            await context.Set<SystemConfig>().AddAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "Mi Título Hero",
                Subtitle = "Mi Subtítulo Hero",
                UrlImageMain = "https://cloud.com/hero.jpg",
                UrlLoginImage = "https://cloud.com/old_login.jpg"
            });
            await context.SaveChangesAsync();

            var request = new SaveLoginBgConfigDto
            {
                ImageLoginBase64OrUrl = "https://cloud.com/new_login.jpg"
            };

            // 2. ACT
            var result = await repository.SaveLoginBgConfigAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Set<SystemConfig>().FirstAsync();
            Assert.Equal("https://cloud.com/new_login.jpg", updated.UrlLoginImage);
            Assert.Equal("https://cloud.com/hero.jpg", updated.UrlImageMain);
            Assert.Equal("Mi Título Hero", updated.TitleMain);
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task SaveLoginBgConfigAsync_WhenImageInputIsNullOrWhitespace_ShouldPreserveExistingLoginImage()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            await context.Set<SystemConfig>().AddAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "Título",
                Subtitle = "Subtítulo",
                UrlImageMain = "https://cloud.com/hero.jpg",
                UrlLoginImage = "https://cloud.com/keep_login.jpg"
            });
            await context.SaveChangesAsync();

            var request = new SaveLoginBgConfigDto
            {
                ImageLoginBase64OrUrl = null
            };

            // 2. ACT
            var result = await repository.SaveLoginBgConfigAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Set<SystemConfig>().FirstAsync();
            Assert.Equal("https://cloud.com/keep_login.jpg", updated.UrlLoginImage);
            storageServiceMock.Verify(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task SaveLoginBgConfigAsync_WhenStorageServiceThrows_ShouldPropagateException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var storageServiceMock = new Mock<IStorageService>();
            storageServiceMock
                .Setup(s => s.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new InvalidOperationException("Falló la subida del fondo de login"));

            var repository = new ConfigurationRepository(context, storageServiceMock.Object);

            var request = new SaveLoginBgConfigDto
            {
                ImageLoginBase64OrUrl = "base64_login_error"
            };

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAsync<InvalidOperationException>(() => repository.SaveLoginBgConfigAsync(request));
        }

        #endregion
    }
}