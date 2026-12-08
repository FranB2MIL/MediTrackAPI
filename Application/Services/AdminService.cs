using Application.Common;
using Application.DTOs.Doctor;
using Application.DTOs.Patient;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public class AdminService : IAdminService
{
    private readonly IDoctorRepository _doctorRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public AdminService(IDoctorRepository doctorRepository, IPatientRepository patientRepository, IAppointmentRepository appointmentRepository)
    {
        _doctorRepository = doctorRepository;
        _patientRepository = patientRepository;
        _appointmentRepository = appointmentRepository;
    }

    public async Task<IEnumerable<AdminPatientDto>> GetPatientsAsync()
    {
        var patients = await _patientRepository.GetWithDoctorsAsync();
        return patients.Select(MapToDto);
    }

    public async Task<UpdateResult> AssignPatientAsync(int doctorId, int patientId)
    {
        // Un médico inactivo no puede recibir pacientes nuevos.
        var doctor = await _doctorRepository.GetByIdAsync(doctorId);
        if (doctor == null || !doctor.IsActive) return UpdateResult.NotFound;

        var patient = await _patientRepository.GetByIdAsync(patientId);
        if (patient == null) return UpdateResult.NotFound;

        // Con TPT el médico y su perfil de paciente comparten Id.
        if (doctorId == patientId) return UpdateResult.Invalid;

        if (await _patientRepository.IsLinkedAsync(doctorId, patientId)) return UpdateResult.Conflict;

        await _patientRepository.AddDoctorPatientAsync(new DoctorPatient
        {
            DoctorId = doctorId,
            PatientId = patientId
        });
        return UpdateResult.Success;
    }

    public async Task<bool> UnassignPatientAsync(int doctorId, int patientId)
    {
        return await _patientRepository.RemoveDoctorPatientAsync(doctorId, patientId);
    }

    // Baja de la cuenta entera. Patients solo trae Patient/Doctor, así que nunca se borra un Admin (404).
    public async Task<bool> DeletePatientAsync(int id)
    {
        var patient = await _patientRepository.GetByIdAsync(id);
        if (patient == null) return false;

        // Primero los turnos: si falla a mitad de camino, la baja se puede reintentar.
        var now = ArgentinaTime.Now();
        await _appointmentRepository.CancelFutureByPatientIdAsync(id, now);

        if (patient is Doctor doctor)
        {
            await _appointmentRepository.CancelFutureByDoctorIdAsync(id, now);
            doctor.Deactivate(now);
        }

        patient.SoftDelete(now);
        await _patientRepository.UpdateAsync(patient);
        return true;
    }

    private static AdminPatientDto MapToDto(Patient patient) => new AdminPatientDto
    {
        Id = patient.Id,
        FirstName = patient.FirstName,
        LastName = patient.LastName,
        DNI = patient.DNI,
        DateOfBirth = patient.DateOfBirth,
        Email = patient.Email,
        PhoneNumber = patient.PhoneNumber,
        HealthInsurance = patient.HealthInsurance,
        InsuranceNumber = patient.InsuranceNumber,
        Doctors = patient.MyDoctors
            .Select(dp => dp.Doctor)
            .OrderBy(d => d.LastName)
            .ThenBy(d => d.FirstName)
            .Select(MapToDoctorSummaryDto)
            .ToList()
    };

    private static DoctorSummaryDto MapToDoctorSummaryDto(Doctor doctor) => new DoctorSummaryDto
    {
        Id = doctor.Id,
        FirstName = doctor.FirstName,
        LastName = doctor.LastName,
        IsActive = doctor.IsActive
    };
}