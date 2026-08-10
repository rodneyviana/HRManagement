using System.ComponentModel.DataAnnotations;

public class TimeEntry
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public DateOnly WorkDate { get; set; }

    public decimal HoursWorked { get; set; }

    public DateTime CreatedUtc { get; set; }

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    public Employee? Employee { get; set; }
}