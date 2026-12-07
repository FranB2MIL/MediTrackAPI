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
              <br>
              <p style="margin:6px 0"><b>Doctor:</b> {doctorName}</p>
              <br>
              <p style="margin:6px 0"><b>Paciente:</b> {patientName}</p>
              <br>
              <p style="margin:6px 0"><b>Fecha:</b> {appointment.Date:dd/MM/yyyy}</p>
              <br>
              <p style="margin:6px 0"><b>Horario:</b> {appointment.StartTime:HH:mm} a {endTime:HH:mm}</p>
              <br>
              <p style="margin:6px 0"><b>Estado:</b> {appointment.Status}</p>
              <br>
              <p style="color:#5C544C;font-size:12px">MediTrack</p>
            </div>
            """;

        return new EmailMessage(recipient.Email, subject, html);
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}