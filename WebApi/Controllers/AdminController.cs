using Application.Common;
using Application.DTOs.Appointment;
using Application.DTOs.Auth;
using Application.DTOs.Patient;
using Application.Interfaces;
using Domain.Entities.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Authorize(Roles = nameof(Role.Admin))]
[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IPatientPortalService _patientPortalService;
    private readonly IAuthService _authService;

    public AdminController(IAdminService adminService, IPatientPortalService patientPortalService, IAuthService authService)
    {
        _adminService = adminService;
        _patientPortalService = patientPortalService;
        _authService = authService;
    }


    [HttpGet("patients")]
    public async Task<IActionResult> GetPatients()
    {
        var patients = await _adminService.GetPatientsAsync();
        return Ok(patients);
    }

    [HttpPost("doctors/{doctorId:int}/patients/{patientId:int}")]
    public async Task<IActionResult> AssignPatient(int doctorId, int patientId)
    {
        var result = await _adminService.AssignPatientAsync(doctorId, patientId);
        return result switch
        {
            UpdateResult.NotFound => NotFound(),
            UpdateResult.Conflict => Conflict(new { message = "El paciente ya está asignado a ese doctor." }),
            UpdateResult.Invalid => BadRequest(new { message = "Un doctor no puede ser asignado como su propio paciente." }),
            _ => NoContent()
        };
    }

    [HttpDelete("doctors/{doctorId:int}/patients/{patientId:int}")]
    public async Task<IActionResult> UnassignPatient(int doctorId, int patientId)
    {
        var removed = await _adminService.UnassignPatientAsync(doctorId, patientId);
        if (!removed) return NotFound();
        return NoContent();
    }


    [HttpGet("patients/{patientId:int}")]
    public async Task<IActionResult> GetPatient(int patientId)
    {
        var profile = await _patientPortalService.GetProfileAsync(patientId);
        if (profile == null) return NotFound();
        return Ok(profile);
    }

    // Alta de paciente por el admin: mismas reglas que el registro (mail y DNI únicos;
    // si había una cuenta borrada con ese mail y DNI, se restaura).
    [HttpPost("patients")]
    public async Task<IActionResult> CreatePatient([FromBody] RegisterPatientDto dto)
    {
        var result = await _authService.RegisterPatientAsync(dto);
        if (result == null) return Conflict(new { message = "Ya existe una cuenta con el mismo mail o DNI." });

        // No se devuelve el token: es la sesión del paciente, no la del admin.
        return StatusCode(StatusCodes.Status201Created, new { email = result.Email });
    }

    [HttpPut("patients/{patientId:int}")]
    public async Task<IActionResult> UpdatePatient(int patientId, [FromBody] AdminUpdatePatientDto dto)
    {
        var result = await _adminService.UpdatePatientAsync(patientId, dto);
        return result switch
        {
            UpdateResult.NotFound => NotFound(),
            UpdateResult.Conflict => Conflict(new { message = "Ya existe una cuenta con ese mail." }),
            _ => NoContent()
        };
    }

    // Baja de la cuenta entera (soft delete). Si es médico, también se da de baja el rol.
    [HttpDelete("patients/{patientId:int}")]
    public async Task<IActionResult> DeletePatient(int patientId)
    {
        var deleted = await _adminService.DeletePatientAsync(patientId);
        if (!deleted) return NotFound();
        return NoContent();
    }


    [HttpGet("patients/{patientId:int}/appointments")]
    public async Task<IActionResult> GetPatientAppointments(int patientId)
    {
        var appointments = await _patientPortalService.GetMyAppointmentsAsync(patientId);
        return Ok(appointments);
    }

    [HttpGet("patients/{patientId:int}/doctors/{doctorId:int}/available-slots")]
    public async Task<IActionResult> GetAvailableSlots(int patientId, int doctorId,
        [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (to.Date < from.Date || (to.Date - from.Date).TotalDays > MaxSlotRangeDays)
            return BadRequest(new { message = $"El rango debe tener 'to' >= 'from' y no superar {MaxSlotRangeDays} días." });

        var slots = await _patientPortalService.GetAvailableSlotsAsync(patientId, doctorId, from, to);
        if (slots == null) return NotFound();
        return Ok(slots);
    }

    [HttpPost("patients/{patientId:int}/appointments")]
    public async Task<IActionResult> BookForPatient(int patientId, [FromBody] CreateMyAppointmentDto dto)
    {
        var (result, appointment) = await _patientPortalService.BookAsync(patientId, dto);
        return result switch
        {
            BookingResult.NotFound => NotFound(),
            BookingResult.Invalid => BadRequest(new { message = "El horario está en el pasado o fuera de la disponibilidad del médico." }),
            BookingResult.Conflict => Conflict(new { message = "Ese horario ya fue reservado." }),
            _ => Created($"/api/admin/patients/{patientId}/appointments/{appointment!.Id}", appointment)
        };
    }

    [HttpPut("patients/{patientId:int}/appointments/{id:int}/cancel")]
    public async Task<IActionResult> CancelPatientAppointment(int patientId, int id)
    {
        var result = await _patientPortalService.CancelMyAppointmentAsync(id, patientId);
        return result switch
        {
            UpdateResult.NotFound => NotFound(),
            UpdateResult.Conflict => Conflict(new { message = "El turno ya pasó o ya está cancelado." }),
            _ => NoContent()
        };
    }

    private const int MaxSlotRangeDays = 31;
}