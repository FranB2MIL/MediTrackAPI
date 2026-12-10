using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Patient;

public class AdminUpdatePatientDto : UpdateMyProfileDto
{
    [EmailAddress]
    public string? Email { get; set; }
}