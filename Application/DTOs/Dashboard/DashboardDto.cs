using Application.DTOs.Places;

namespace Application.DTOs.Dashboard
{
    // DTO principal que agrupa todas las métricas del Dashboard
    public class DashboardMetricsDto
    {
        public int TotalPlaces { get; set; }
        public int TotalWorkers { get; set; }
        public int TotalApprovedReviews { get; set; }
        public int TotalPendingReviews { get; set; }

        // Listado para el gráfico: Total de Reseñas por Lugar (Aprobadas + Pendientes)
        public List<PlaceReviewChartDto> ChartData { get; set; } = new();

        // Listado para la tabla: Últimas Reseñas Pendientes de Moderación
        public List<CommentModerationDto> PendingReviews { get; set; } = new();
    }

    // DTO para representar cada barra del gráfico
    public class PlaceReviewChartDto
    {
        public string PlaceName { get; set; } = string.Empty;
        public int ReviewCount { get; set; }
    }
}