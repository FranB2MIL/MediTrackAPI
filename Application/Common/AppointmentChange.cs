namespace Application.Common;

// Qué le pasó al turno; define el asunto y el texto del mail.
public enum AppointmentChange
{
    Booked,
    Modified,
    Cancelled
}