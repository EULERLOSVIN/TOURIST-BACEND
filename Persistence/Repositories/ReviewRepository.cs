using Application.DTOs.Authentication;
using Application.DTOs.Places;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly ApplicationDbContext _context;

        public ReviewRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---- 🔍 1. OBTENER RESEÑAS PAGINADAS CON FILTROS DE ESTADO Y BÚSQUEDA ----
        public async Task<PagedResultDto<CommentModerationDto>> GetPagedCommentsAsync(CommentFilterRequestDto filter)
        {
            var query = _context.Set<Persistence.Comment>()
                .Include(c => c.IdPlaceNavigation)
                .Include(c => c.IdCommentStateNavigation)
                .AsQueryable();

            // 🎯 Filtro por Estado: 1 -> Pendiente, 2 -> Aprobado
            if (!string.IsNullOrWhiteSpace(filter.State))
            {
                string stateLower = filter.State.Trim().ToLower();

                if (stateLower == "pendiente" || stateLower == "1")
                {
                    query = query.Where(c => c.IdCommentState == 1);
                }
                else if (stateLower == "aprobado" || stateLower == "2")
                {
                    query = query.Where(c => c.IdCommentState == 2);
                }
            }

            // 🔍 Filtro por Término de Búsqueda (Nombre Turista, Texto o Nombre del Lugar)
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                string term = filter.SearchTerm.Trim().ToLower();

#pragma warning disable CS0108
                query = query.Where(c => (c.NameUser != null && c.NameUser.ToLower().Contains(term)) ||
                                         (c.IdPlaceNavigation != null && c.IdPlaceNavigation.Name.ToLower().Contains(term)) ||
                                         EF.Functions.Like(c.Comment1, $"%{term}%"));
#pragma warning restore CS0108
            }

            int totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(c => c.CreationDate) // Los más recientes primero
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(c => new CommentModerationDto
                {
                    IdComment = c.IdComment,
                    NameUser = string.IsNullOrWhiteSpace(c.NameUser) ? "Turista Anónimo" : c.NameUser,
                    Qualification = c.Qualification,
                    CommentText = c.Comment1, // Mapeo dinámico de EF Core
                    CreationDate = c.CreationDate,
                    IdPlace = c.IdPlace,
                    PlaceName = c.IdPlaceNavigation != null ? c.IdPlaceNavigation.Name : "Lugar Desconocido",
                    IdCommentState = c.IdCommentState,
                    StateName = c.IdCommentStateNavigation != null
                        ? c.IdCommentStateNavigation.Name
                        : (c.IdCommentState == 1 ? "Pendiente" : "Aprobado")
                })
                .ToListAsync();

            int totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);

            return new PagedResultDto<CommentModerationDto>
            {
                Items = items,
                TotalItems = totalItems,
                PageNumber = filter.PageNumber,
                TotalPages = totalPages
            };
        }

        // ---- ✅ 2. APROBAR RESEÑA (CAMBIAR DE ESTADO 1 "PENDIENTE" A ESTADO 2 "APROBADO") ----
        public async Task<bool> ApproveCommentAsync(int idComment)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Buscamos el comentario en estado Pendiente (1)
                var oldComment = await _context.Set<Persistence.Comment>()
                    .FirstOrDefaultAsync(c => c.IdComment == idComment);

                if (oldComment == null) return false;

                // Si ya está en estado 2 (Aprobado), no hacemos nada
                if (oldComment.IdCommentState == 2) return true;

                // 🚀 Instanciamos un nuevo registro para evitar la restricción de Primary Key Compuesta
                var approvedComment = new Persistence.Comment
                {
                    NameUser = oldComment.NameUser,
                    Qualification = oldComment.Qualification,
                    CreationDate = oldComment.CreationDate,
                    IdPlace = oldComment.IdPlace,
                    IdCommentState = 2 // 👈 Cambiamos a Estado 2: Aprobado
                };

                // Recuperamos dinámicamente el texto del comentario (Comment / Comment1)
#pragma warning disable CS0108
                var propertyOld = oldComment.GetType().GetProperty("Comment1") ?? oldComment.GetType().GetProperty("Comment");
                var propertyNew = approvedComment.GetType().GetProperty("Comment1") ?? approvedComment.GetType().GetProperty("Comment");
#pragma warning restore CS0108

                if (propertyOld != null && propertyNew != null)
                {
                    var textValue = propertyOld.GetValue(oldComment);
                    propertyNew.SetValue(approvedComment, textValue);
                }

                // 1. Borramos la fila con IdCommentState = 1
                _context.Set<Persistence.Comment>().Remove(oldComment);
                await _context.SaveChangesAsync();

                // 2. Insertamos la nueva fila con IdCommentState = 2
                await _context.Set<Persistence.Comment>().AddAsync(approvedComment);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"[TingoGo Error] Error al aprobar reseña: {ex.Message}");
                throw;
            }
        }

        // ---- 🗑️ 3. RECHAZAR RESEÑA (ELIMINACIÓN FÍSICA EN SQL SERVER) ----
        public async Task<bool> RejectCommentAsync(int idComment)
        {
            var comment = await _context.Set<Persistence.Comment>()
                .FirstOrDefaultAsync(c => c.IdComment == idComment);

            if (comment == null) return false;

            _context.Set<Persistence.Comment>().Remove(comment);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}