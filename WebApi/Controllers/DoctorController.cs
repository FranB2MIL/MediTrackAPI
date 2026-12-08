using Application.Common;
using Application.DTOs.Doctor;
using Application.Interfaces;
using Domain.Entities.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    [Authorize(Roles = nameof(Role.Admin))]
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorController : ControllerBase
    {
        private readonly IDoctorService _doctorService;
        public DoctorController(IDoctorService doctorService)
        {
            _doctorService = doctorService;
        }
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DoctorDto>>> GetAll()
        {
            var doctors = await _doctorService.GetAllAsync();
            return Ok(doctors);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<DoctorDto>> GetById(int id)
        {
            var doctor = await _doctorService.GetByIdAsync(id);
            if (doctor == null) return NotFound();
            return Ok(doctor);
        }


        [HttpPost]
        public async Task<ActionResult<DoctorDto>> Create([FromBody] CreateDoctorDto dto)
        {
            var (result, doctor) = await _doctorService.AddAsync(dto);
            return result switch
            {
                CreateDoctorResult.Conflict => Conflict(new { message = "Ya existe una cuenta con ese mail o un paciente con ese DNI." }),
                // Médico dado de baja con ese mail: se reactiva la cuenta existente (mismo Id).
                CreateDoctorResult.Reactivated => Ok(doctor),
                _ => CreatedAtAction(nameof(GetById), new { id = doctor!.Id }, doctor)
            };
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateDoctorDto dto)
        {
            var result = await _doctorService.UpdateAsync(id, dto);
            return result switch
            {
                UpdateResult.NotFound => NotFound(),
                UpdateResult.Conflict => Conflict(new { message = "Ya existe una cuenta con ese mail." }),
                _ => NoContent()
            };
        }

        // Baja del rol médico (la cuenta sigue como paciente).
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _doctorService.DeleteAsync(id);
            if (result == UpdateResult.NotFound) return NotFound();
            return NoContent();
        }

        [HttpPost("{id}/reactivate")]
        public async Task<IActionResult> Reactivate(int id)
        {
            var result = await _doctorService.ReactivateAsync(id);
            if (result == UpdateResult.NotFound) return NotFound();
            return NoContent();
        }
    }
}