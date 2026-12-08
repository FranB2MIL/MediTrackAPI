using Application.Common;
using Application.DTOs.Doctor;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public class DoctorService : IDoctorService
{
    private readonly IDoctorRepository _doctorRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPasswordHasher _passwordHasher;

    public DoctorService(IDoctorRepository doctorRepository, IUserRepository userRepository, IPatientRepository patientRepository, IAppointmentRepository appointmentRepository, IPasswordHasher passwordHasher)
    {
        _doctorRepository = doctorRepository;
        _userRepository = userRepository;
        _patientRepository = patientRepository;
        _appointmentRepository = appointmentRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<IEnumerable<DoctorDto>> GetAllAsync()
    {
        var doctors = await _doctorRepository.GetAllAsync();
        return doctors.Select(MapToDto);
    }

    public async Task<DoctorDto?> GetByIdAsync(int id)
    {
        var doctor = await _doctorRepository.GetByIdAsync(id);
        return doctor == null ? null : MapToDto(doctor);
    }

    public async Task<(CreateDoctorResult Result, DoctorDto? Doctor)> AddAsync(CreateDoctorDto dto)
    {
        var email = EmailNormalizer.Normalize(dto.Email);

        var existing = await _userRepository.GetByEmailIncludingDeletedAsync(email);
        if (existing != null)
        {
            // Médico dado de baja (rol o cuenta): se reactiva tal cual estaba, con su contraseña. Se ignora el DTO.
            if (existing is Doctor doctorToReactivate && (!doctorToReactivate.IsActive || doctorToReactivate.IsDeleted))
            {
                doctorToReactivate.Restore();
                doctorToReactivate.Reactivate();
                await _doctorRepository.UpdateAsync(doctorToReactivate);
                return (CreateDoctorResult.Reactivated, MapToDto(doctorToReactivate));
            }

            // Médico activo, Patient o Admin: EF no permite cambiar el tipo de una entidad (TPT), así que es conflicto.
            return (CreateDoctorResult.Conflict, null);
        }

        if (await _patientRepository.GetByDniIncludingDeletedAsync(dto.DNI) != null) return (CreateDoctorResult.Conflict, null);

        var doctor = new Doctor
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = email,
            Password = _passwordHasher.Hash(dto.Password),
            DNI = dto.DNI,
            DateOfBirth = dto.DateOfBirth!.Value,
            PhoneNumber = dto.PhoneNumber,
            HealthInsurance = dto.HealthInsurance,
            InsuranceNumber = dto.InsuranceNumber
        };

        await _doctorRepository.AddAsync(doctor);
        return (CreateDoctorResult.Created, MapToDto(doctor));
    }

    public async Task<UpdateResult> UpdateAsync(int id, UpdateDoctorDto dto)
    {
        var doctor = await _doctorRepository.GetByIdAsync(id);
        if (doctor == null) return UpdateResult.NotFound;

        // Incluye borrados: el índice único de Email también los cubre.
        var email = EmailNormalizer.Normalize(dto.Email);
        var userWithEmail = await _userRepository.GetByEmailIncludingDeletedAsync(email);
        if (userWithEmail != null && userWithEmail.Id != doctor.Id) return UpdateResult.Conflict;

        doctor.FirstName = dto.FirstName;
        doctor.LastName = dto.LastName;
        doctor.Email = email;

        await _doctorRepository.UpdateAsync(doctor);
        return UpdateResult.Success;
    }

    // Baja del rol médico: la cuenta sigue como paciente. Se conservan Availability y DoctorPatient para poder reactivarlo.
    public async Task<UpdateResult> DeleteAsync(int id)
    {
        var doctor = await _doctorRepository.GetByIdAsync(id);
        if (doctor == null) return UpdateResult.NotFound;

        // Primero los turnos: si falla a mitad de camino, la baja se puede reintentar.
        var now = ArgentinaTime.Now();
        await _appointmentRepository.CancelFutureByDoctorIdAsync(id, now);

        doctor.Deactivate(now);
        await _doctorRepository.UpdateAsync(doctor);
        return UpdateResult.Success;
    }

    // Reactiva el rol médico; si la cuenta estaba borrada, también la restaura.
    public async Task<UpdateResult> ReactivateAsync(int id)
    {
        var doctor = await _doctorRepository.GetByIdIncludingDeletedAsync(id);
        if (doctor == null) return UpdateResult.NotFound;

        if (doctor.IsDeleted) doctor.Restore();
        doctor.Reactivate();

        await _doctorRepository.UpdateAsync(doctor);
        return UpdateResult.Success;
    }

    private static DoctorDto MapToDto(Doctor doctor) => new DoctorDto
    {
        Id = doctor.Id,
        FirstName = doctor.FirstName,
        LastName = doctor.LastName,
        Email = doctor.Email,
        IsActive = doctor.IsActive
    };
}
