using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Progress;

public class ProgressLogDto
{
    public long Id { get; set; }
    public long TraineeId { get; set; }
    public decimal? Weight { get; set; }
    public decimal? BodyFatPercentage { get; set; }
    public decimal? Chest { get; set; }
    public decimal? Waist { get; set; }
    public decimal? Arm { get; set; }
    public string? Notes { get; set; }
    public DateTime LoggedAt { get; set; }
}

public class CreateProgressLogRequest
{
    public long? TraineeId { get; set; }
    public decimal? Weight { get; set; }
    public decimal? BodyFatPercentage { get; set; }
    public decimal? Chest { get; set; }
    public decimal? Waist { get; set; }
    public decimal? Arm { get; set; }
    public string? Notes { get; set; }
}
