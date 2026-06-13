using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Attendance;

public class AttendanceDto
{
    public long Id { get; set; }
    public long TraineeId { get; set; }
    public string? TraineeName { get; set; }
    public DateTime CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
}

public class CheckInRequest
{
    public long? TraineeId { get; set; }
}

public class CheckOutRequest
{
    [Required] public long AttendanceId { get; set; }
}
