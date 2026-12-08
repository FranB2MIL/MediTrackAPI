using Domain.Entities.Enums;

namespace Domain.Entities
{
    // Todo médico es también paciente: hereda los datos y las relaciones de Patient.
    public class Doctor : Patient
    {
        // Baja del rol médico: la cuenta sigue viva como paciente.
        public bool IsActive { get; private set; } = true;
        public DateTime? DeactivatedAt { get; private set; }

        // Lado médico de las relaciones (vía DoctorId).
        public ICollection<DoctorPatient> MyPatients { get; set; } = new List<DoctorPatient>();
        public ICollection<Appointment> Schedule { get; set; } = new List<Appointment>();

        // Inactivo: solo los roles de paciente (el JWT no lleva el rol Doctor).
        public override IEnumerable<Role> Roles => IsActive ? [Role.Doctor, .. base.Roles] : base.Roles;

        // Idempotente: si ya estaba inactivo conserva la fecha original.
        public void Deactivate(DateTime now)
        {
            if (!IsActive) return;
            IsActive = false;
            DeactivatedAt = now;
        }

        public void Reactivate()
        {
            IsActive = true;
            DeactivatedAt = null;
        }
    }
}
