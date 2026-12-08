using Application.Common;

namespace Application.Interfaces;

public interface IAppointmentNotifier
{
    // Nunca lanza: un mail que falla no puede tirar abajo la reserva ya guardada.
    Task NotifyAsync(int appointmentId, AppointmentChange change);
}