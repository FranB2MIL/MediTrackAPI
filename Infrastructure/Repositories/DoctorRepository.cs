using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class DoctorRepository : BaseRepository<Doctor>, IDoctorRepository
    {
        public DoctorRepository(MediTrackDbContext context) : base(context)
        {
        }

        // Incluye médicos borrados: el paciente no pierde de vista a los médicos que lo atendieron.
        public async Task<IEnumerable<Doctor>> GetByPatientIdAsync(int patientId)
        {
            return await _dbSet
                .IgnoreQueryFilters([MediTrackDbContext.SoftDeleteFilter])
                .Where(d => d.MyPatients.Any(dp => dp.PatientId == patientId))
                .OrderBy(d => d.LastName)
                .ThenBy(d => d.FirstName)
                .ToListAsync();
        }

        public override async Task<IEnumerable<Doctor>> GetAllAsync()
        {
            return await _dbSet
                .OrderBy(d => d.LastName)
                .ThenBy(d => d.FirstName)
                .ToListAsync();
        }

        public async Task<Doctor?> GetByIdIncludingDeletedAsync(int id)
        {
            return await _dbSet
                .IgnoreQueryFilters([MediTrackDbContext.SoftDeleteFilter])
                .FirstOrDefaultAsync(d => d.Id == id);
        }
    }
}
