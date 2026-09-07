using Application.DTOs.Dashboard;
using Application.DTOs.Places;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repositories
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly ApplicationDbContext _context;

        public DashboardRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardMetricsDto> GetDashboardMetricsAsync()
        {
            // 1. Contar Total de Lugares
            int totalPlaces = await _context.Set<Persistence.Place>().CountAsync();

            // 2. Contar Trabajadores / Administradores
            int totalWorkers = await _context.Set<Persistence.Account>()
                .Where(a => a.IdRole == 1 || a.IdRole == 2)
                .CountAsync();

            // 3. Contar Reseñas Aprobadas (Estado 2) y Pendientes (Estado 1)
            int totalApprovedReviews = await _context.Set<Persistence.Comment>()
                .Where(c => c.IdCommentState == 2)
                .CountAsync();

            int totalPendingReviews = await _context.Set<Persistence.Comment>()
                .Where(c => c.IdCommentState == 1)
                .CountAsync();

            // 4. Agrupar TODAS las Reseñas (Aprobadas y Pendientes) por Lugar (Top 7 para el Gráfico)
            var chartData = await _context.Set<Persistence.Comment>()
                .Where(c => c.IdPlaceNavigation != null) // 👈 Sin restricción de estado para contabilizar el total acumulado
                .GroupBy(c => c.IdPlaceNavigation!.Name)
                .Select(g => new PlaceReviewChartDto
                {
                    PlaceName = g.Key,
                    ReviewCount = g.Count()
                })
                .OrderByDescending(x => x.ReviewCount)
                .Take(7)
                .ToListAsync();

            // 5. Obtener las últimas Reseñas Pendientes para la Tabla de Moderación
            var pendingReviews = await _context.Set<Persistence.Comment>()
                .Include(c => c.IdPlaceNavigation)
                .Include(c => c.IdCommentStateNavigation)
                .Where(c => c.IdCommentState == 1)
                .OrderByDescending(c => c.CreationDate)
                .Take(5)
                .Select(c => new CommentModerationDto
                {
                    IdComment = c.IdComment,
                    NameUser = string.IsNullOrWhiteSpace(c.NameUser) ? "Turista Anónimo" : c.NameUser,
                    Qualification = c.Qualification,
                    CommentText = c.Comment1,
                    CreationDate = c.CreationDate,
                    IdPlace = c.IdPlace,
                    PlaceName = c.IdPlaceNavigation != null ? c.IdPlaceNavigation.Name : "Lugar Desconocido",
                    IdCommentState = c.IdCommentState,
                    StateName = "Pendiente"
                })
                .ToListAsync();

            return new DashboardMetricsDto
            {
                TotalPlaces = totalPlaces,
                TotalWorkers = totalWorkers,
                TotalApprovedReviews = totalApprovedReviews,
                TotalPendingReviews = totalPendingReviews,
                ChartData = chartData,
                PendingReviews = pendingReviews
            };
        }
    }
}