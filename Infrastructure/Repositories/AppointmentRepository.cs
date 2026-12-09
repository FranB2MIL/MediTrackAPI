using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Interfaces;
using Infrastructure.Persistance;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class AppointmentRepository : BaseRepository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(MediTrackDbContext context) : base(context)
    {

    }

    // Incluye pacientes borrados: la agenda sigue mostrando su nombre en turnos pasados.
    public async Task<IEnumerable<Appointment>> GetByDoctorAndRangeAsync(int doctorId, DateTime from, DateTime to)
    {
        return await _dbSet
            .IgnoreQueryFilters([MediTrackDbContext.SoftDeleteFilter])
            .Where(a => a.DoctorId == doctorId && a.Date >= from && a.Date <= to)
            .Include(a => a.Patient)
            .OrderBy(a => a.Date)
            .ThenBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Appointment?> GetByIdWithPatientAsync(int id)
    {
        return await _dbSet
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    // Paciente + doctor + disponibilidad (duración): lo que necesita el mail del turno.
    public async Task<Appointment?> GetByIdWithParticipantsAsync(int id)
    {
        return await _dbSet
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Include(a => a.Availability)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Appointment?> GetByIdAndDoctorIdAsync(int id, int doctorId)
    {
        return await _dbSet
            .IgnoreQueryFilters([MediTrackDbContext.SoftDeleteFilter])
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctorId);
    }

    public async Task<bool> TryAddAsync(Appointment appointment)
    {
        await _dbSet.AddAsync(appointment);
        return await TrySaveAsync(appointment);
    }

    public async Task<bool> TryUpdateAsync(Appointment appointment)
    {
        _dbSet.Update(appointment);
        return await TrySaveAsync(appointment);
    }

    // false si se viola el índice único de horario (DoctorId, Date, StartTime) de turnos no cancelados
    private async Task<bool> TrySaveAsync(Appointment appointment)
    {
        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlUniqueIndexViolation or SqlUniqueConstraintViolation })
        {
            _context.Entry(appointment).State = EntityState.Detached;
            return false;
        }
    }

    private const int SqlUniqueIndexViolation = 2601;      // clave duplicada en índice único
    private const int SqlUniqueConstraintViolation = 2627; // violación de constraint UNIQUE / PK

    public async Task<IEnumerable<Appointment>> GetActiveByDoctorAndRangeAsync(int doctorId, DateTime from, DateTime to)
    {
        return await _dbSet
            .Where(a => a.DoctorId == doctorId && a.Date >= from && a.Date <= to && a.Status != AppointmentStatus.Cancelado)
            .ToListAsync();
    }

    // IgnoreQueryFilters: Doctor es navegación requerida; con el filtro el Include genera INNER JOIN y descarta los turnos de médicos borrados.
    public async Task<IEnumerable<Appointment>> GetByPatientIdAsync(int patientId)
    {
        return await _dbSet
            .IgnoreQueryFilters([MediTrackDbContext.SoftDeleteFilter])
            .Where(a => a.PatientId == patientId)
            .Include(a => a.Doctor)
            .Include(a => a.Availability)
            .OrderBy(a => a.Date)
            .ThenBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Appointment?> GetByIdAndPatientIdAsync(int id, int patientId)
    {
        return await _dbSet
            .IgnoreQueryFilters([MediTrackDbContext.SoftDeleteFilter])
            .Include(a => a.Doctor)
            .Include(a => a.Availability)
            .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == patientId);
    }

    public async Task<IEnumerable<Appointment>> GetFutureReservedByAvailabilityIdAsync(int availabilityId, DateTime now)
    {
        var today = now.Date;
        var currentTime = TimeOnly.FromDateTime(now);

        return await _dbSet
            .Where(a => a.AvailabilityId == availabilityId &&
                        a.Status == AppointmentStatus.Reservado &&
                        (a.Date > today || (a.Date == today && a.StartTime > currentTime)))
            .ToListAsync();
    }

    // Bajas: cancela en una sola sentencia los turnos futuros no cancelados (sin mails).
    public async Task<int> CancelFutureByDoctorIdAsync(int doctorId, DateTime now)
    {
        return await CancelFutureAsync(_dbSet.Where(a => a.DoctorId == doctorId), now);
    }

    public async Task<int> CancelFutureByPatientIdAsync(int patientId, DateTime now)
    {
        return await CancelFutureAsync(_dbSet.Where(a => a.PatientId == patientId), now);
    }

    private static async Task<int> CancelFutureAsync(IQueryable<Appointment> query, DateTime now)
    {
        var today = now.Date;
        var currentTime = TimeOnly.FromDateTime(now);

        return await query
            .Where(a => a.Status != AppointmentStatus.Cancelado &&
                        (a.Date > today || (a.Date == today && a.StartTime > currentTime)))
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, AppointmentStatus.Cancelado));
    }
}