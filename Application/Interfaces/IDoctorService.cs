using Application.Common;
using Application.DTOs.Doctor;

namespace Application.Interfaces;

public interface IDoctorService
{
    Task<IEnumerable<DoctorDto>> GetAllAsync();
    Task<DoctorDto?> GetByIdAsync(int id);
    Task<(CreateDoctorResult Result, DoctorDto? Doctor)> AddAsync(CreateDoctorDto createDoctorDto);
    Task<UpdateResult> UpdateAsync(int id, UpdateDoctorDto updateDoctorDto);
    Task<UpdateResult> DeleteAsync(int id);
    Task<UpdateResult> ReactivateAsync(int id);
}
