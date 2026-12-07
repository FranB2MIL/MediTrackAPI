using System.Net;
using Application.Common;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class AppointmentNotifier : IAppointmentNotifier
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IEmailQueue _emailQueue;
    private readonly ILogger<AppointmentNotifier> _logger;

    public AppointmentNotifier(IAppointmentRepository appointmentRepository, IEmailQueue emailQueue, ILogger<AppointmentNotifier> logger)
    {
        _appointmentRepository = appointmentRepository;
        _emailQueue = emailQueue;
        _logger = logger;
    }

    public async Task NotifyAsync(int appointmentId, AppointmentChange change)
    {
        try
        {
            var appointment = await _appointmentRepository.GetByIdWithParticipantsAsync(appointmentId);
            if (appointment?.Patient == null) return;

            var patient = appointment.Patient;
            var doctor = appointment.Doctor;

            _emailQueue.TryEnqueue(BuildMessage(appointment, change, recipient: patient, isDoctor: false));
            _emailQueue.TryEnqueue(BuildMessage(appointment, change, recipient: doctor, isDoctor: true));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo preparar el mail del turno {AppointmentId} ({Change}).", appointmentId, change);
        }
    }

    private static EmailMessage BuildMessage(Appointment appointment, AppointmentChange change, User recipient, bool isDoctor)
    {
        var subject = (change, isDoctor) switch
        {
            (AppointmentChange.Booked, false) => "Tu turno fue confirmado",
            (AppointmentChange.Booked, true) => "Nuevo turno reservado",
            (AppointmentChange.Modified, false) => "Tu turno fue modificado",
            (AppointmentChange.Modified, true) => "Se modificó un turno",
            (AppointmentChange.Cancelled, false) => "Tu turno fue cancelado",
            _ => "Se canceló un turno"
        };

        var endTime = appointment.StartTime.AddMinutes(appointment.Availability.AppointmentDuration);
        var doctorName = Encode($"{appointment.Doctor.FirstName} {appointment.Doctor.LastName}");
        var patientName = Encode($"{appointment.Patient!.FirstName} {appointment.Patient.LastName}");

        var html = $"""
            <div style="font-family:Arial,sans-serif;color:#2B2320;max-width:480px">
              <h2 style="color:#C0392B">{subject}</h2>
              <p>Hola {Encode(recipient.FirstName)}, este es el detalle del turno:</p>
              <table cellpadding="6" style="border-collapse:collapse">
                <tr><td><b>Doctor</b></td><td>{doctorName}</td></tr>
                <tr><td><b>Paciente</b></td><td>{patientName}</td></tr>
                <tr><td><b>Fecha</b></td><td>{appointment.Date:dd/MM/yyyy}</td></tr>
                <tr><td><b>Horario</b></td><td>{appointment.StartTime:HH:mm} a {endTime:HH:mm}</td></tr>
                <tr><td><b>Estado</b></td><td>{appointment.Status}</td></tr>
              </table>
              <p style="color:#5C544C;font-size:12px">MediTrack</p>
            </div>
            """;

        return new EmailMessage(recipient.Email, subject, html);
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}