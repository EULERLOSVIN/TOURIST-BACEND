using Application.DTOs.Authentication;
using Application.DTOs.Places;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repositories
{
    public class PlaceRepository : IPlaceRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IStorageService _storageService; // 👈 1. Inyectamos la interfaz del servicio externo

        public PlaceRepository(ApplicationDbContext context, IStorageService storageService)
        {
            _context = context;
            _storageService = storageService; // 👈 2. Asignamos el servicio
        }

        // ---- 🏷️ 1. METADATOS: CARGAR CATEGORÍAS DESDE CATEGORYOFPLACE ----
        public async Task<List<CategoryLookupDto>> GetPlacesCategoriesAsync(CancellationToken cancellationToken)
        {
            return await _context.Set<Persistence.CategoryOfPlace>()
                .Select(c => new CategoryLookupDto
                {
                    IdCategory = c.IdCategoryOfPlace,
                    CategoryName = c.Name
                })
                .ToListAsync(cancellationToken);
        }

        // ---- ➕ 2. REGISTRAR LUGAR TURÍSTICO CON SUS ENTIDADES HIJAS ----
        public async Task<bool> RegisterPlaceAsync(RegisterPlaceRequestDto request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // A. Insertar el Atractivo Principal en la tabla 'Place'
                var newPlace = new Persistence.Place
                {
                    Name = request.Title,
                    Description = request.Description,
                    Ubication = request.City,
                    LinkGoogleMaps = request.GoogleMapsLink,
                    BusinessHours = request.Schedule,
                    CostAdult = request.PriceAdult,
                    CostChild = request.PriceChild,
                    DestinationState = request.StateToPublic ? "Abierto al Público" : "Cerrado Temporalmente",
                    IdCategoryOfPlace = request.IdCategory
                };

                await _context.Set<Persistence.Place>().AddAsync(newPlace);
                await _context.SaveChangesAsync();

                // 🚀 B. CORREGIDO: Subir imágenes Base64 a ImgBB e insertar URLs en 'ImagePlace'
                if (request.Gallery != null && request.Gallery.Any())
                {
                    bool primero = true;
                    int contador = 1;

                    foreach (var base64Foto in request.Gallery)
                    {
                        string nombreArchivo = $"tingogo_{newPlace.IdPlace}_foto_{contador}";

                        // Enviamos a la nube y recuperamos el enlace público de internet
                        string urlPublicaCloud = await _storageService.UploadFileAsync(base64Foto, nombreArchivo);

                        var img = new Persistence.ImagePlace
                        {
                            IdPlace = newPlace.IdPlace,
                            UrlImage = urlPublicaCloud, // 👈 Ahora sí es una URL real de internet
                            IsMain = primero
                        };
                        await _context.Set<Persistence.ImagePlace>().AddAsync(img);
                        primero = false;
                        contador++;
                    }
                }

                // C. Insertar la Recomendación indispensable en la tabla 'Recommendation'
                if (!string.IsNullOrWhiteSpace(request.Recommendations))
                {
                    var rec = new Persistence.Recommendation
                    {
                        IdPlace = newPlace.IdPlace,
                        Text = request.Recommendations
                    };
                    await _context.Set<Persistence.Recommendation>().AddAsync(rec);
                }

                // D. Insertar las Actividades Disponibles en la tabla 'ActivityAbailable'
                if (request.ActivitiesNames != null && request.ActivitiesNames.Any())
                {
                    foreach (var activityName in request.ActivitiesNames)
                    {
                        var act = new Persistence.ActivityAbailable
                        {
                            IdPlace = newPlace.IdPlace,
                            Name = activityName
                        };
                        await _context.Set<Persistence.ActivityAbailable>().AddAsync(act);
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

        // ---- 🔍 3. LISTAR LUGARES TURÍSTICOS CON FILTROS Y PAGINACIÓN ----
        public async Task<PagedResultDto<PlaceDetailsDto>> GetPagedPlacesAsync(PlaceFilterRequestDto filter)
        {
            var query = _context.Set<Persistence.Place>()
                .Include(p => p.ImagePlaces)
                .Include(p => p.Recommendations)
                .Include(p => p.ActivityAbailables)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                string term = filter.SearchTerm.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term) ||
                                         p.Ubication.ToLower().Contains(term));
            }

            if (filter.IdCategoryOfPlace.HasValue && filter.IdCategoryOfPlace.Value > 0)
            {
                query = query.Where(p => p.IdCategoryOfPlace == filter.IdCategoryOfPlace.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.DestinationState))
            {
                query = query.Where(p => p.DestinationState == filter.DestinationState);
            }

            int totalItems = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.Name)
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(p => new PlaceDetailsDto
                {
                    IdPlace = p.IdPlace,
                    Name = p.Name,
                    Description = p.Description,
                    Ubication = p.Ubication,
                    LinkGoogleMaps = p.LinkGoogleMaps,
                    BusinessHours = p.BusinessHours,
                    CostAdult = p.CostAdult,
                    CostChild = p.CostChild,
                    DestinationState = p.DestinationState,
                    IdCategoryOfPlace = p.IdCategoryOfPlace,
                    GalleryUrls = p.ImagePlaces.Select(img => img.UrlImage).ToList(),
                    Recommendations = p.Recommendations.Select(r => r.Text).ToList(),
                    Activities = p.ActivityAbailables.Select(a => a.Name).ToList()
                })
                .ToListAsync();

            int totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);

            return new PagedResultDto<PlaceDetailsDto>
            {
                Items = items,
                TotalItems = totalItems,
                PageNumber = filter.PageNumber,
                TotalPages = totalPages
            };
        }

        // ---- 🔄 4. MODIFICAR LUGAR TURÍSTICO CON SUS ENTIDADES HIJAS ----
        public async Task<bool> UpdatePlaceAsync(UpdatePlaceRequestDto request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var place = await _context.Set<Persistence.Place>()
                    .FirstOrDefaultAsync(p => p.IdPlace == request.IdPlace);

                if (place == null) return false;

                place.Name = request.Title;
                place.Description = request.Description;
                place.Ubication = request.City;
                place.LinkGoogleMaps = request.GoogleMapsLink;
                place.BusinessHours = request.Schedule;
                place.CostAdult = request.PriceAdult;
                place.CostChild = request.PriceChild;
                place.DestinationState = request.StateToPublic ? "Abierto al Público" : "Cerrado Temporalmente";
                place.IdCategoryOfPlace = request.IdCategory;

                _context.Set<Persistence.Place>().Update(place);

                // 🚀 C. CORREGIDO: Remover anteriores, subir los nuevos Base64 a ImgBB e insertar
                var oldImages = await _context.Set<Persistence.ImagePlace>()
                    .Where(img => img.IdPlace == request.IdPlace).ToListAsync();
                _context.Set<Persistence.ImagePlace>().RemoveRange(oldImages);

                if (request.Gallery != null && request.Gallery.Any())
                {
                    bool primero = true;
                    int contador = 1;
                    foreach (var base64Foto in request.Gallery)
                    {
                        string nombreArchivo = $"tingogo_{place.IdPlace}_foto_edit_{contador}";

                        // Si Angular manda una URL existente no se vuelve a subir, pero si es un Base64 nuevo, pasa por ImgBB
                        string urlPublicaCloud = base64Foto.StartsWith("http")
                            ? base64Foto
                            : await _storageService.UploadFileAsync(base64Foto, nombreArchivo);

                        var img = new Persistence.ImagePlace
                        {
                            IdPlace = place.IdPlace,
                            UrlImage = urlPublicaCloud,
                            IsMain = primero
                        };
                        await _context.Set<Persistence.ImagePlace>().AddAsync(img);
                        primero = false;
                        contador++;
                    }
                }

                // D. Actualizar Recomendación (Recommendation)
                var oldRecs = await _context.Set<Persistence.Recommendation>()
                    .Where(r => r.IdPlace == request.IdPlace).ToListAsync();
                _context.Set<Persistence.Recommendation>().RemoveRange(oldRecs);

                if (!string.IsNullOrWhiteSpace(request.Recommendations))
                {
                    var rec = new Persistence.Recommendation
                    {
                        IdPlace = place.IdPlace,
                        Text = request.Recommendations
                    };
                    await _context.Set<Persistence.Recommendation>().AddAsync(rec);
                }

                // E. Actualizar Actividades (ActivityAbailable)
                var oldActivities = await _context.Set<Persistence.ActivityAbailable>()
                    .Where(a => a.IdPlace == request.IdPlace).ToListAsync();
                _context.Set<Persistence.ActivityAbailable>().RemoveRange(oldActivities);

                if (request.ActivitiesNames != null && request.ActivitiesNames.Any())
                {
                    foreach (var activityName in request.ActivitiesNames)
                    {
                        var act = new Persistence.ActivityAbailable
                        {
                            IdPlace = place.IdPlace,
                            Name = activityName
                        };
                        await _context.Set<Persistence.ActivityAbailable>().AddAsync(act);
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

        // ---- 🗑️ 5. ELIMINAR LUGAR TURÍSTICO CON SUS ENTIDADES HIJAS ----
        public async Task<bool> DeletePlaceAsync(int idPlace)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var place = await _context.Set<Persistence.Place>()
                    .FirstOrDefaultAsync(p => p.IdPlace == idPlace);

                if (place == null) return false;

                var images = await _context.Set<Persistence.ImagePlace>()
                    .Where(img => img.IdPlace == idPlace).ToListAsync();
                if (images.Any()) _context.Set<Persistence.ImagePlace>().RemoveRange(images);

                var recommendations = await _context.Set<Persistence.Recommendation>()
                    .Where(r => r.IdPlace == idPlace).ToListAsync();
                if (recommendations.Any()) _context.Set<Persistence.Recommendation>().RemoveRange(recommendations);

                var activities = await _context.Set<Persistence.ActivityAbailable>()
                    .Where(a => a.IdPlace == idPlace).ToListAsync();
                if (activities.Any()) _context.Set<Persistence.ActivityAbailable>().RemoveRange(activities);

                _context.Set<Persistence.Place>().Remove(place);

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

        // ---- 🗺️ 6. ENDPOINT PÚBLICO: LISTAR ATRACTIVOS CON COMENTARIOS REALES PARA EL TURISTA ----
        public async Task<PagedResultDto<TouristPlaceDetailsDto>> GetTouristPagedPlacesAsync(TouristPlaceFilterRequestDto filter)
        {
            var query = _context.Set<Persistence.Place>()
                .Include(p => p.ImagePlaces)
                .Include(p => p.Recommendations)
                .Include(p => p.ActivityAbailables)
                .Include(p => p.Comments) // 👈 Cambiado al nombre real de tu tabla relacional
                .Where(p => p.DestinationState == "Abierto al Público")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                string term = filter.SearchTerm.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term) ||
                                         p.Ubication.ToLower().Contains(term));
            }

            if (filter.IdCategoryOfPlace.HasValue && filter.IdCategoryOfPlace.Value > 0)
            {
                query = query.Where(p => p.IdCategoryOfPlace == filter.IdCategoryOfPlace.Value);
            }

            int totalItems = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.Name)
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(p => new TouristPlaceDetailsDto
                {
                    IdPlace = p.IdPlace,
                    Name = p.Name,
                    Description = p.Description,
                    Ubication = p.Ubication,
                    LinkGoogleMaps = p.LinkGoogleMaps,
                    BusinessHours = p.BusinessHours,
                    CostAdult = p.CostAdult,
                    CostChild = p.CostChild,
                    DestinationState = p.DestinationState,
                    IdCategoryOfPlace = p.IdCategoryOfPlace,

                    CategoryName = _context.Set<Persistence.CategoryOfPlace>()
                        .Where(c => c.IdCategoryOfPlace == p.IdCategoryOfPlace)
                        .Select(c => c.Name)
                        .FirstOrDefault() ?? "General",

                    GalleryUrls = p.ImagePlaces.Select(img => img.UrlImage).ToList(),
                    Recommendations = p.Recommendations.Select(r => r.Text).ToList(),
                    Activities = p.ActivityAbailables.Select(a => a.Name).ToList(),

                    // 🚀 MAPEO CORREGIDO: Usando los nombres de tu diagrama de base de datos
                    Comments = p.Comments.Select(c => new TouristCommentDto
                    {
                        IdComment = c.IdComment,
                        NameUser = c.NameUser,
                        Qualification = c.Qualification,
                        CommentText = c.Comment1
                    }).ToList()
                })
                .ToListAsync();

            int totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);

            return new PagedResultDto<TouristPlaceDetailsDto>
            {
                Items = items,
                TotalItems = totalItems,
                PageNumber = filter.PageNumber,
                TotalPages = totalPages
            };
        }

        // ---- ➕ 7. AGREGAR COMENTARIO/OPINIÓN DESDE LA APP PÚBLICA (CORREGIDO) ----
        public async Task<bool> AddPlaceCommentAsync(AddCommentRequestDto request)
        {
            try
            {
                // Instanciamos la entidad usando el namespace explícito para evitar conflictos de tipado
                var newComment = new Persistence.Comment();

                newComment.NameUser = string.IsNullOrWhiteSpace(request.NameUser) ? "Turista Anónimo" : request.NameUser;
                newComment.Qualification = request.Qualification < 1 ? 1 : (request.Qualification > 5 ? 5 : request.Qualification);
                newComment.CreationDate = DateTime.Now;
                newComment.IdPlace = request.IdPlace;
                newComment.IdCommentState = 1; // 1: Visible/Aprobado por defecto según tu diagrama

                // 🚀 SOLUCIÓN AL CONFLICTO DE NOMBRES DE ENTITY FRAMEWORK:
                // Probamos dinámicamente cuál fue el nombre que asignó EF a la columna 'comment'
#pragma warning disable CS0108
                var propertyComment = newComment.GetType().GetProperty("Comment1") ?? newComment.GetType().GetProperty("Comment");
#pragma warning restore CS0108

                if (propertyComment != null)
                {
                    propertyComment.SetValue(newComment, request.Comment);
                }
                else
                {
                    throw new InvalidOperationException("No se encontró la propiedad mapeada para el texto del comentario en la entidad de EF Core.");
                }

                await _context.Set<Persistence.Comment>().AddAsync(newComment);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                // Esto te permitirá ver el error real en la consola de .NET si algo más falla (como la FK de CommentState)
                Console.WriteLine($"[TingoGo Error] Error al insertar comentario en SQL Server: {ex.Message}");
                throw;
            }
        }
    }
}