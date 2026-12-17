using Application.DTOs.Authentication;
using Application.DTOs.Places;
using Application.DTOs.Publicity;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repositories
{
    public class PublicityRepository : IPublicityRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IStorageService _storageService;

        public PublicityRepository(ApplicationDbContext context, IStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }


        public async Task<PublicityInitialDataDto> GetInitialDataAsync(BusinessFilterRequestDto filter, CancellationToken cancellationToken)
        {
            var categories = await _context.Set<Persistence.BusinessCategory>()
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new BusinessCategoryLookupDto
                {
                    IdBusinessCategory = c.IdBusinessCategory,
                    Name = c.Name
                })
                .ToListAsync(cancellationToken);

            var allBusinessesQuery = _context.Set<Persistence.Business>()
                .AsNoTracking();

            var totalSponsors = await allBusinessesQuery.CountAsync(cancellationToken);
            var activeCampaigns = await allBusinessesQuery.CountAsync(b => b.State, cancellationToken);
            var inactiveCampaigns = totalSponsors - activeCampaigns;
            var monthlyRevenueActive = await allBusinessesQuery
                .Where(b => b.State)
                .SumAsync(b => (decimal?)b.MonthlyFee, cancellationToken) ?? 0m;

            var byCategory = await _context.Set<Persistence.BusinessCategory>()
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryChartItemDto
                {
                    // Verifica los nombres exactos de propiedades en CategoryChartItemDto
                    CategoryName = c.Name,
                    Count = _context.Set<Persistence.Business>()
                        .Count(b => b.IdBusinessCategory == c.IdBusinessCategory)
                })
                .ToListAsync(cancellationToken);

            var filteredQuery = allBusinessesQuery;

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.Trim().ToLower();
                filteredQuery = filteredQuery.Where(b =>
                    b.Name.ToLower().Contains(term) ||
                    b.OwnerName.ToLower().Contains(term) ||
                    b.IdBusinessCategoryNavigation.Name.ToLower().Contains(term));
            }

            if (filter.IdBusinessCategory.HasValue && filter.IdBusinessCategory.Value > 0)
            {
                filteredQuery = filteredQuery.Where(b => b.IdBusinessCategory == filter.IdBusinessCategory.Value);
            }

            if (filter.State.HasValue)
            {
                filteredQuery = filteredQuery.Where(b => b.State == filter.State.Value);
            }

            var pageNumber = filter.PageNumber <= 0 ? 1 : filter.PageNumber;
            var pageSize = filter.PageSize <= 0 ? 10 : filter.PageSize;

            var orderedQuery = filteredQuery.OrderByDescending(b => b.IdBusiness);
            var totalItems = await orderedQuery.CountAsync(cancellationToken);

            var items = await orderedQuery
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(b => new BusinessDto
                {
                    IdBusiness = b.IdBusiness,
                    Name = b.Name,
                    ShortDescription = b.ShortDescription,
                    ImageUrl = b.ImageUrl,
                    Address = b.Address,
                    WhatsappNumber = b.WhatsappNumber,
                    State = b.State,
                    LinkGoogleMaps = b.LinkGoogleMaps,
                    OwnerName = b.OwnerName,
                    MonthlyFee = b.MonthlyFee,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    IdBusinessCategory = b.IdBusinessCategory,
                    CategoryName = b.IdBusinessCategoryNavigation.Name,
                    LinkedPlaceIds = b.BusinessPlaces.Select(bp => bp.IdPlace).ToList(),
                    LinkedPlaceNames = b.BusinessPlaces.Select(bp => bp.IdPlaceNavigation.Name).ToList()
                })
                .ToListAsync(cancellationToken);

            var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return new PublicityInitialDataDto
            {
                Categories = categories,
                Analytics = new PublicityAnalyticsDto
                {
                    TotalSponsors = totalSponsors,
                    ActiveCampaigns = activeCampaigns,
                    InactiveCampaigns = inactiveCampaigns,
                    MonthlyRevenueActive = monthlyRevenueActive,
                    ByCategory = byCategory
                },
                Businesses = new PagedResultDto<BusinessDto>
                {
                    Items = items,
                    TotalItems = totalItems,
                    PageNumber = pageNumber,
                    TotalPages = totalPages
                }
            };
        }

        // ---- 1. METADATOS: CARGAR CATEGORÍAS DESDE BUSINESSCATEGORY ----
        public async Task<List<BusinessCategoryLookupDto>> GetBusinessCategoriesAsync(CancellationToken cancellationToken)
        {
            return await _context.Set<Persistence.BusinessCategory>()
                .OrderBy(c => c.Name)
                .Select(c => new BusinessCategoryLookupDto
                {
                    IdBusinessCategory = c.IdBusinessCategory,
                    Name = c.Name
                })
                .ToListAsync(cancellationToken);
        }

        // ---- 2. REGISTRAR NEGOCIO PATROCINADO CON SUS LUGARES VINCULADOS ----
        // ---- 2. REGISTRAR NEGOCIO PATROCINADO CON SUS LUGARES VINCULADOS ----
        public async Task<bool> RegisterBusinessAsync(RegisterBusinessRequestDto request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                string? urlPublicaCloud = null;

                // Subir imagen Base64 a ImgBB usando IStorageService (o reutilizar URL si ya es http/https)
                if (!string.IsNullOrWhiteSpace(request.ImageBase64))
                {
                    if (request.ImageBase64.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        request.ImageBase64.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        urlPublicaCloud = request.ImageBase64.Trim();
                    }
                    else
                    {
                        string nombreArchivo = $"tingogo_business_{Guid.NewGuid():N}";
                        string uploadedUrl = await _storageService.UploadFileAsync(request.ImageBase64, nombreArchivo);
                        urlPublicaCloud = string.IsNullOrWhiteSpace(uploadedUrl) ? null : uploadedUrl;
                    }
                }

                // A. Insertar el comercio en la tabla 'Business'
                var newBusiness = new Persistence.Business
                {
                    Name = request.Name.Trim(),
                    ShortDescription = request.ShortDescription?.Trim(),
                    ImageUrl = urlPublicaCloud,
                    Address = request.Address?.Trim(),
                    WhatsappNumber = request.WhatsappNumber.Trim(),
                    State = request.State,
                    LinkGoogleMaps = request.LinkGoogleMaps?.Trim(),
                    OwnerName = request.OwnerName.Trim(),
                    MonthlyFee = request.MonthlyFee,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    IdBusinessCategory = request.IdBusinessCategory
                };

                await _context.Set<Persistence.Business>().AddAsync(newBusiness);
                await _context.SaveChangesAsync();

                // B. Si se seleccionaron lugares turísticos cercanos válidos, insertarlos en 'BusinessPlace'
                if (request.PlaceIds != null && request.PlaceIds.Any())
                {
                    var distinctPlaceIds = request.PlaceIds
                        .Where(id => id > 0)
                        .Distinct()
                        .ToList();

                    var validPlaceIds = await _context.Set<Persistence.Place>()
                        .AsNoTracking()
                        .Where(p => distinctPlaceIds.Contains(p.IdPlace))
                        .Select(p => p.IdPlace)
                        .ToListAsync();

                    foreach (var idPlace in validPlaceIds)
                    {
                        var businessPlace = new Persistence.BusinessPlace
                        {
                            IdBusiness = newBusiness.IdBusiness,
                            IdPlace = idPlace
                        };
                        await _context.Set<Persistence.BusinessPlace>().AddAsync(businessPlace);
                    }

                    if (validPlaceIds.Any())
                    {
                        await _context.SaveChangesAsync();
                    }
                }

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ---- 3. LISTAR NEGOCIOS PATROCINADOS CON FILTROS Y PAGINACIÓN ----
        public async Task<PagedResultDto<BusinessDto>> GetPagedBusinessesAsync(BusinessFilterRequestDto filter)
        {
            var query = _context.Set<Persistence.Business>()
                .Include(b => b.IdBusinessCategoryNavigation)
                .Include(b => b.BusinessPlaces)
                    .ThenInclude(bp => bp.IdBusinessNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                string term = filter.SearchTerm.Trim().ToLower();
                query = query.Where(b => b.Name.ToLower().Contains(term) ||
                                         b.OwnerName.ToLower().Contains(term) ||
                                         (b.Address != null && b.Address.ToLower().Contains(term)));
            }

            if (filter.IdBusinessCategory.HasValue && filter.IdBusinessCategory.Value > 0)
            {
                query = query.Where(b => b.IdBusinessCategory == filter.IdBusinessCategory.Value);
            }

            if (filter.State.HasValue)
            {
                query = query.Where(b => b.State == filter.State.Value);
            }

            int totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(b => b.IdBusiness)
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(b => new BusinessDto
                {
                    IdBusiness = b.IdBusiness,
                    Name = b.Name,
                    ShortDescription = b.ShortDescription,
                    ImageUrl = b.ImageUrl,
                    Address = b.Address,
                    WhatsappNumber = b.WhatsappNumber,
                    State = b.State,
                    LinkGoogleMaps = b.LinkGoogleMaps,
                    OwnerName = b.OwnerName,
                    MonthlyFee = b.MonthlyFee,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    IdBusinessCategory = b.IdBusinessCategory,
                    CategoryName = b.IdBusinessCategoryNavigation.Name,
                    LinkedPlaceIds = b.BusinessPlaces.Select(bp => bp.IdPlace).ToList(),
                    LinkedPlaceNames = b.BusinessPlaces.Select(bp => bp.IdBusinessNavigation.Name).ToList()
                })
                .ToListAsync();

            int totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);

            return new PagedResultDto<BusinessDto>
            {
                Items = items,
                TotalItems = totalItems,
                PageNumber = filter.PageNumber,
                TotalPages = totalPages
            };
        }

        // ---- 4. MODIFICAR NEGOCIO PATROCINADO Y SUS LUGARES VINCULADOS ----
        public async Task<bool> UpdateBusinessAsync(UpdateBusinessRequestDto request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var business = await _context.Set<Persistence.Business>()
                    .FirstOrDefaultAsync(b => b.IdBusiness == request.IdBusiness);

                if (business == null) return false;

                // Si Angular manda una nueva imagen en Base64, la subimos a ImgBB; si manda la URL http actual, la conservamos
                if (!string.IsNullOrWhiteSpace(request.ImageBase64))
                {
                    business.ImageUrl = request.ImageBase64.StartsWith("http")
                        ? request.ImageBase64
                        : await _storageService.UploadFileAsync(request.ImageBase64, $"tingogo_business_{business.IdBusiness}_edit");
                }

                business.Name = request.Name;
                business.ShortDescription = request.ShortDescription;
                business.Address = request.Address;
                business.WhatsappNumber = request.WhatsappNumber;
                business.State = request.State;
                business.LinkGoogleMaps = request.LinkGoogleMaps;
                business.OwnerName = request.OwnerName;
                business.MonthlyFee = request.MonthlyFee;
                business.StartDate = request.StartDate;
                business.EndDate = request.EndDate;
                business.IdBusinessCategory = request.IdBusinessCategory;

                _context.Set<Persistence.Business>().Update(business);

                // Reemplazar vinculaciones en 'BussinessPlace'
                var oldLinks = await _context.Set<Persistence.BusinessPlace>()
                    .Where(bp => bp.IdBusiness == request.IdBusiness)
                    .ToListAsync();
                _context.Set<Persistence.BusinessPlace>().RemoveRange(oldLinks);

                if (request.PlaceIds != null && request.PlaceIds.Any())
                {
                    foreach (var idPlace in request.PlaceIds.Distinct())
                    {
                        var newLink = new Persistence.BusinessPlace
                        {
                            IdBusiness = business.IdBusiness,
                            IdPlace = idPlace
                        };
                        await _context.Set<Persistence.BusinessPlace>().AddAsync(newLink);
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ---- 5. ACTIVAR / DESACTIVAR PUBLICIDAD (TOGGLE STATE BIT) ----
        public async Task<bool> ToggleBusinessStateAsync(int idBusiness)
        {
            var business = await _context.Set<Persistence.Business>()
                .FirstOrDefaultAsync(b => b.IdBusiness == idBusiness);

            if (business == null) return false;

            business.State = !business.State;
            _context.Set<Persistence.Business>().Update(business);
            await _context.SaveChangesAsync();
            return true;
        }

        // ---- 6. ELIMINAR NEGOCIO PATROCINADO Y SUS ENTIDADES HIJAS ----
        public async Task<bool> DeleteBusinessAsync(int idBusiness)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var business = await _context.Set<Persistence.Business>()
                    .FirstOrDefaultAsync(b => b.IdBusiness == idBusiness);

                if (business == null) return false;

                var links = await _context.Set<Persistence.BusinessPlace>()
                    .Where(bp => bp.IdBusiness == idBusiness)
                    .ToListAsync();
                if (links.Any()) _context.Set<Persistence.BusinessPlace>().RemoveRange(links);

                _context.Set<Persistence.Business>().Remove(business);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ---- 7. ANALÍTICA PARA KPIs Y GRÁFICO DE DONA EN ECHARTS ----
        public async Task<PublicityAnalyticsDto> GetPublicityAnalyticsAsync()
        {
            var allBusinesses = await _context.Set<Persistence.Business>()
                .Include(b => b.IdBusinessCategoryNavigation)
                .ToListAsync();

            // Agrupa por categoría incluyendo aquellas que tengan 0 registros para mantener consistente el gráfico
            var categories = await _context.Set<Persistence.BusinessCategory>().ToListAsync();

            var byCategory = categories.Select(cat => new CategoryChartItemDto
            {
                CategoryName = cat.Name,
                Count = allBusinesses.Count(b => b.IdBusinessCategory == cat.IdBusinessCategory)
            }).ToList();

            return new PublicityAnalyticsDto
            {
                TotalSponsors = allBusinesses.Count,
                ActiveCampaigns = allBusinesses.Count(b => b.State),
                InactiveCampaigns = allBusinesses.Count(b => !b.State),
                MonthlyRevenueActive = allBusinesses.Where(b => b.State).Sum(b => b.MonthlyFee),
                ByCategory = byCategory
            };
        }

        // ---- 8. ENDPOINT PÚBLICO: NEGOCIOS ACTIVOS GENERALES (SIN LUGAR ESPECÍFICO VINCULADO) ----
        public async Task<List<BusinessDto>> GetActiveGlobalBusinessesAsync()
        {
            return await _context.Set<Persistence.Business>()
                .Include(b => b.IdBusinessCategoryNavigation)
                .Where(b => b.State && !b.BusinessPlaces.Any())
                .OrderBy(b => b.Name)
                .Select(b => new BusinessDto
                {
                    IdBusiness = b.IdBusiness,
                    Name = b.Name,
                    ShortDescription = b.ShortDescription,
                    ImageUrl = b.ImageUrl,
                    Address = b.Address,
                    WhatsappNumber = b.WhatsappNumber,
                    LinkGoogleMaps = b.LinkGoogleMaps,
                    IdBusinessCategory = b.IdBusinessCategory,
                    CategoryName = b.IdBusinessCategoryNavigation.Name
                })
                .ToListAsync();
        }

        // ---- 9. ENDPOINT PÚBLICO: NEGOCIOS ACTIVOS VINCULADOS AL DETALLE DE UN ATRACTIVO ----
        public async Task<List<BusinessDto>> GetActiveBusinessesByPlaceAsync(int idPlace)
        {
            return await _context.Set<Persistence.Business>()
                .Include(b => b.IdBusinessCategoryNavigation)
                .Where(b => b.State && b.BusinessPlaces.Any(bp => bp.IdPlace == idPlace))
                .OrderBy(b => b.Name)
                .Select(b => new BusinessDto
                {
                    IdBusiness = b.IdBusiness,
                    Name = b.Name,
                    ShortDescription = b.ShortDescription,
                    ImageUrl = b.ImageUrl,
                    Address = b.Address,
                    WhatsappNumber = b.WhatsappNumber,
                    LinkGoogleMaps = b.LinkGoogleMaps,
                    IdBusinessCategory = b.IdBusinessCategory,
                    CategoryName = b.IdBusinessCategoryNavigation.Name
                })
                .ToListAsync();
        }

        public async Task<bool> RegisterBusinessCategoryAsync(RegisterBusinessCategoryRequestDto request, CancellationToken cancellationToken)
        {
            var normalizedName = request.Name.Trim();

            // Evita duplicados (ignorando mayúsculas/minúsculas)
            var exists = await _context.Set<Persistence.BusinessCategory>()
                .AnyAsync(c => c.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

            if (exists)
                return false;

            var category = new Persistence.BusinessCategory
            {
                Name = normalizedName
            };

            await _context.Set<Persistence.BusinessCategory>().AddAsync(category, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        // ---- EDITAR CATEGORÍA DE NEGOCIOS ----
        public async Task<bool> UpdateBusinessCategoryAsync(UpdateBusinessCategoryRequestDto request, CancellationToken cancellationToken)
        {
            var category = await _context.Set<Persistence.BusinessCategory>()
                .FirstOrDefaultAsync(c => c.IdBusinessCategory == request.IdBusinessCategory, cancellationToken);

            if (category == null)
                return false;

            var normalizedName = request.Name.Trim();

            // Evita que se repita el nombre en otra categoría distinta
            var duplicate = await _context.Set<Persistence.BusinessCategory>()
                .AnyAsync(c => c.IdBusinessCategory != request.IdBusinessCategory &&
                               c.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

            if (duplicate)
                return false;

            category.Name = normalizedName;
            _context.Set<Persistence.BusinessCategory>().Update(category);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}