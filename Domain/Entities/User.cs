using Domain.Entities.Enums;

namespace Domain.Entities;

// Raíz de la jerarquía TPT (tabla Users). Es abstracta: toda cuenta es Admin, Patient o Doctor.
public abstract class User
{
    public int Id { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;

    // Baja de la cuenta entera (soft delete). El filtro global "SoftDelete" la oculta de todas las consultas.
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    // Cada subclase declara sus roles; el orden define la prioridad de portal (Admin, Doctor, Patient).
    public abstract IEnumerable<Role> Roles { get; }

    // Idempotente: si ya estaba borrada conserva la fecha original.
    public void SoftDelete(DateTime now)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedAt = now;
    }

    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
    }
}
