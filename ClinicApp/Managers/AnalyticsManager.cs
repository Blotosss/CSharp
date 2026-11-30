using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AnalyticsManager
{
    private readonly AppointmentManager _appointments;
    private readonly DoctorManager _doctors;
    private readonly PatientManager _patients;

    public AnalyticsManager(AppointmentManager appointments, DoctorManager doctors, PatientManager patients)
    {
        _appointments = appointments;
        _doctors = doctors;
        _patients = patients;
    }

    public IEnumerable<DoctorStats> ComputeDoctorStats()
    {
        Appointment[] appointments = _appointments.GetAll();
        return _doctors.GetAll().Select(doctor =>
        {
            Appointment[] doctorAppointments = appointments.Where(appointment => appointment.DoctorId == doctor.Id).ToArray();
            int count = doctorAppointments.Count();
            decimal revenue = doctorAppointments.Sum(appointment => appointment.GetCost());
            DateTime lastDate = doctorAppointments.Any() ? doctorAppointments.Max(appointment => appointment.ScheduledAt) : DateTime.MinValue;
            return new DoctorStats(doctor.Id, doctor.FullName, count, revenue, lastDate);
        });
    }

    public IEnumerable<PatientStats> ComputePatientStats()
    {
        Appointment[] appointments = _appointments.GetAll();
        return _patients.GetAll().Select(patient =>
        {
            Appointment[] patientAppointments = appointments.Where(appointment => appointment.PatientId == patient.Id).ToArray();
            int count = patientAppointments.Count();
            decimal totalSpent = patientAppointments.Sum(appointment => appointment.GetCost());
            DateTime lastDate = patientAppointments.Any() ? patientAppointments.Max(appointment => appointment.ScheduledAt) : DateTime.MinValue;
            return new PatientStats(patient.Id, patient.FullName, count, totalSpent, lastDate);
        });
    }
}
