using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Managers;

public class ReportManager
{
    private readonly AppointmentManager _appointments;
    private readonly DoctorManager _doctors;
    private readonly PatientManager _patients;

    public ReportManager(AppointmentManager appointments, DoctorManager doctors, PatientManager patients)
    {
        _appointments = appointments;
        _doctors = doctors;
        _patients = patients;
    }

    public IEnumerable<SpecialityReport> GetSpecialityStats()
    {
        Doctor[] doctors = _doctors.GetAll();
        Appointment[] appointments = _appointments.GetAll();
        return doctors.GroupBy(doctor => doctor.Speciality)
            .Select(group =>
            {
                int[] doctorIds = group.Select(doctor => doctor.Id).ToArray();
                Appointment[] specialityAppointments = appointments.Where(appointment => doctorIds.Contains(appointment.DoctorId)).ToArray();
                return new SpecialityReport(group.Key, group.Count(), specialityAppointments.Count(), specialityAppointments.Sum(appointment => appointment.GetCost()));
            })
            .OrderByDescending(report => report.TotalRevenue);
    }

    public string? FindBusiestDoctorName()
    {
        Appointment[] appointments = _appointments.GetAll();
        return _doctors.GetAll()
            .Select(doctor => new
            {
                doctor.FullName,
                AppointmentCount = appointments.Count(appointment => appointment.DoctorId == doctor.Id)
            })
            .OrderByDescending(doctor => doctor.AppointmentCount)
            .FirstOrDefault()?.FullName;
    }

    public IEnumerable<string> GetPatientsWithMultipleVisits(int minVisits)
    {
        var visitGroups = _appointments.GetAll().GroupBy(appointment => appointment.PatientId)
            .Where(group => group.Count() >= minVisits);
        return visitGroups.Join(_patients.GetAll(), group => group.Key, patient => patient.Id, (group, patient) => patient.FullName);
    }

    public IEnumerable<DoctorStats> GetTopEarners(int n)
    {
        return new AnalyticsManager(_appointments, _doctors, _patients).ComputeDoctorStats()
            .OrderByDescending(stats => stats.TotalRevenue)
            .Take(n);
    }

    public bool HasAnyUrgentAppointments()
    {
        return _appointments.GetAll().Any(appointment => appointment is UrgentAppointment);
    }

    public IEnumerable<Speciality> GetActiveSpecialities()
    {
        return _doctors.GetAll().Select(doctor => doctor.Speciality).Distinct().OrderBy(speciality => speciality);
    }

    public IEnumerable<(int Year, int Month, decimal Total)> GetMonthlyRevenue()
    {
        return _appointments.GetAll()
            .GroupBy(appointment => new { Year = appointment.ScheduledAt.Year, Month = appointment.ScheduledAt.Month })
            .Select(group => (Year: group.Key.Year, Month: group.Key.Month, Total: group.Sum(appointment => appointment.GetCost())))
            .OrderBy(month => month.Year)
            .ThenBy(month => month.Month);
    }
}
