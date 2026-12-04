using System.Globalization;
using ClinicApp.Managers;
using ClinicApp.Models;
using ClinicApp.Enums;
using ClinicApp.Interfaces;
using ClinicApp.Comparators;
using ClinicApp.Utils;
using ClinicApp.Extensions;

namespace ClinicApp;

class Program
{
    private static void OnAppointmentBookedConsole(object? sender, ClinicApp.Events.AppointmentEventArgs e)
    {
        Console.WriteLine($"[EVENT] Запис #{e.AppointmentId} створено: пацієнт #{e.PatientId} → лікар #{e.DoctorId}, {e.ScheduledAt:dd.MM.yyyy HH:mm}");
    }

    static void Main(string[] args)
    {
        Clinic clinic = new Clinic("Медична клініка");
        clinic.Appointments.AppointmentBooked += OnAppointmentBookedConsole;
        if (clinic.Session.Exists())
        {
            Console.Write("Знайдено збережену сесію. Завантажити? (y/n): ");
            if ((Console.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
                Console.WriteLine($"Завантажено {clinic.Session.Load(clinic)} пацієнтів.");
        }

        while (true)
        {
            Console.WriteLine("╔════════════════════════════════════════════════╗");
            Console.WriteLine("║                  МЕДИЧНА КЛІНІКА               ║");
            Console.WriteLine("╠════════════════════════════════════════════════╣");
            Console.WriteLine("║ 1. Пацієнти       — реєстрація, пошук          ║");
            Console.WriteLine("║ 2. Лікарі         — персонал, розклад          ║");
            Console.WriteLine("║ 3. Записи         — прийоми, скасування        ║");
            Console.WriteLine("║ 4. Медична картка — діагнози, рецепти          ║");
            Console.WriteLine("║ 5. Рахунки        — оплата, борги              ║");
            Console.WriteLine("║ 6. Черга          — очікування, прийом         ║");
            Console.WriteLine("║ 7. Звіт           — загальна статистика        ║");
            Console.WriteLine("║ 8. Аналітика      — рейтинги та звіти          ║");
            Console.WriteLine("║ 9. Плани лікування — рефлексія, атрибути       ║");
            Console.WriteLine("║ 10. Файли                                      ║");
            Console.WriteLine("║ 11. Звіти                                      ║");
            Console.WriteLine("║ 12. Фільтри       — Func, Action, Pipeline     ║");
            Console.WriteLine("║ 0. Вийти                                       ║");
            Console.WriteLine("╚════════════════════════════════════════════════╝");
            Console.Write("Оберіть розділ: ");

            if (!int.TryParse(Console.ReadLine(), out int choice))
            {
                Console.WriteLine("Невірний ввід. Спробуйте ще раз.");
                continue;
            }

            switch (choice)
            {
                case 1:
                    PatientsMenu(clinic);
                    break;
                case 2:
                    DoctorsMenu(clinic);
                    break;
                case 3:
                    AppointmentsMenu(clinic);
                    break;
                case 4:
                    MedicalRecordsMenu(clinic);
                    break;
                case 5:
                    BillingMenu(clinic);
                    break;
                case 6:
                    WaitingRoomMenu(clinic);
                    break;
                case 7:
                    ShowReport(clinic);
                    break;
                case 8:
                    AnalyticsMenu(clinic);
                    break;
                case 9:
                    TreatmentPlansMenu(clinic);
                    break;
                case 10:
                    FilesMenu(clinic);
                    break;
                case 11:
                    ReportsMenu(clinic);
                    break;
                case 12:
                    FunctionalMenu(clinic);
                    break;
                case 0:
                    clinic.Tracker.PrintSummary();
                    clinic.Tracker.SaveSummary();
                    Console.Write("Зберегти сесію? (y/n): ");
                    if ((Console.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
                    {
                        clinic.Session.Save(clinic);
                        Console.WriteLine("Сесію збережено.");
                    }
                    Console.WriteLine("Вихід з програми...");
                    return;
                default:
                    Console.WriteLine("Невідомий розділ. Спробуйте знову.");
                    break;
            }
        }
    }

    private static void FilesMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n— Файли —");
            Console.WriteLine("1. Останні рядки лога");
            Console.WriteLine("2. Очистити лог");
            Console.WriteLine("3. Експортувати всі звіти");
            Console.WriteLine("4. Імпорт пацієнтів з CSV");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");
            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;
            switch (choice)
            {
                case 1:
                    Console.Write("Кількість рядків: ");
                    if (int.TryParse(Console.ReadLine(), out int n) && n > 0)
                    {
                        string[] lines = clinic.Logger.GetLastLines(n);
                        for (int i = 0; i < lines.Length; i++) Console.WriteLine(lines[i]);
                    }
                    break;
                case 2:
                    clinic.Logger.Clear(); Console.WriteLine("Лог очищено."); break;
                case 3:
                    string[] paths = clinic.Exporter.ExportAll();
                    for (int i = 0; i < paths.Length; i++) Console.WriteLine(paths[i]);
                    break;
                case 4:
                    Console.Write("Шлях до CSV: ");
                    ImportResult result = CsvImporter.ImportPatients(clinic, Console.ReadLine() ?? "");
                    result.Print(); break;
                case 0: return;
            }
        }
    }

    private static void PatientsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n— Пацієнти ————————————————————————");
            Console.WriteLine("1. Зареєструвати пацієнта");
            Console.WriteLine("2. Знайти пацієнта за ID");
            Console.WriteLine("3. Вивести всіх пацієнтів");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                    Console.Write("Ім'я: ");
                    string fn = Console.ReadLine() ?? "";
                    Console.Write("Прізвище: ");
                    string ln = Console.ReadLine() ?? "";
                    Console.Write("Дата народження (dd.MM.yyyy): ");
                    string dobStr = Console.ReadLine() ?? "";
                    if (DateTime.TryParseExact(dobStr, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dob))
                    {
                        Console.WriteLine("Група крові (0 - Unknown, 1 - OPositive, 2 - ONegative, 3 - APositive, 4 - ANegative, 5 - BPositive, 6 - BNegative, 7 - ABPositive, 8 - ABNegative): ");
                        if (int.TryParse(Console.ReadLine(), out int bloodTypeInt))
                        {
                            Console.Write("Телефон: ");
                            string ph = Console.ReadLine() ?? "";
                            Patient patient = new Patient(fn, ln, dob, (BloodType)bloodTypeInt, ph);
                            clinic.Patients.Add(patient);
                            
                        }
                    }
                    else
                    {
                        Console.WriteLine("Некоректний формат дати.");
                    }
                    break;
                case 2:
                    Console.Write("ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int id))
                    {
                        var p = clinic.Patients.FindById(id);
                        if (p != null) Console.WriteLine(p);
                        else Console.WriteLine("Пацієнта не знайдено.");
                    }
                    break;
                case 3:
                    clinic.Patients.DisplayAll();
                    break;
                case 0:
                    return;
            }
        }
    }

    private static void DoctorsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n— Лікарі ——————————————————————————");
            Console.WriteLine("1. Додати лікаря");
            Console.WriteLine("2. Вивести всіх лікарів");
            Console.WriteLine("3. Перевірити доступність лікаря зараз");
            Console.WriteLine("4. Змінити розклад лікаря");
            Console.WriteLine("5. Вільні години лікаря");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                    Console.Write("Ім'я: ");
                    string fn = Console.ReadLine() ?? "";
                    Console.Write("Прізвище: ");
                    string ln = Console.ReadLine() ?? "";
                    Console.WriteLine("Спеціальність (0 - General, 1 - Surgeon, 2 - Dentist, 3 - Therapist, 4 - Neurologist): ");
                    if (int.TryParse(Console.ReadLine(), out int spec))
                    {
                        Doctor doctor = new Doctor(fn, ln, (Speciality)spec);
                        clinic.Doctors.Add(doctor);
                        clinic.Logger.LogInfo($"Додано лікаря #{doctor.Id}: {doctor.FullName}");
                    }
                    break;
                case 2:
                    clinic.Doctors.DisplayAll();
                    break;
                case 3:
                    Console.Write("ID лікаря: ");
                    if (int.TryParse(Console.ReadLine(), out int id))
                    {
                        var d = clinic.Doctors.FindById(id);
                        if (d != null)
                        {
                            Console.WriteLine(d.IsAvailableNow ? "Доступний зараз" : "Не в робочий час");
                        }
                    }
                    break;
                case 4:
                    Console.Write("ID лікаря: ");
                    if (int.TryParse(Console.ReadLine(), out int docId))
                    {
                        var d = clinic.Doctors.FindById(docId);
                        if (d != null)
                        {
                            Console.Write("Початок та кінець розкладу через пробіл: ");
                            string[] parts = (Console.ReadLine() ?? "").Split(' ');
                            if (parts.Length == 2 && int.TryParse(parts[0], out int start) && int.TryParse(parts[1], out int end))
                            {
                                d.Schedule = new WorkSchedule(start, end);
                                Console.WriteLine("Розклад оновлено.");
                            }
                        }
                    }
                    break;
                case 5:
                    Console.Write("ID лікаря: ");
                    if (int.TryParse(Console.ReadLine(), out int sDocId))
                    {
                        Doctor? doctor = clinic.Doctors.FindById(sDocId);
                        if (doctor == null)
                        {
                            Console.WriteLine("Лікаря не знайдено.");
                            break;
                        }
                        ISchedulable schedulable = doctor;

                        Console.Write("Дата (dd.MM.yyyy): ");
                        string dateStr = Console.ReadLine() ?? "";
                        if (DateTime.TryParseExact(dateStr, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
                        {
                            Console.Write("Скільки слотів: ");
                            if (int.TryParse(Console.ReadLine(), out int slotCount))
                            {
                                try
                                {
                                    DateTime[] slots = schedulable.GetAvailableSlots(parsedDate, slotCount);
                                    foreach (var slot in slots)
                                    {
                                        Console.WriteLine(slot.ToString("HH:mm"));
                                    }
                                }
                                catch (ArgumentOutOfRangeException ex)
                                {
                                    clinic.Logger.LogWarning($"Помилка введення: {ex.Message}");
                                    Console.WriteLine($"Помилка: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Некоректна кількість слотів.");
                            }
                        }
                        else
                        {
                            Console.WriteLine("Некоректний формат дати.");
                        }
                    }
                    break;
                case 0:
                    return;
            }
        }
    }

    private static void AppointmentsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n— Записи ——————————————————————————");
            Console.WriteLine("1. Записати на прийом");
            Console.WriteLine("2. Скасувати запис");
            Console.WriteLine("3. Завершити запис");
            Console.WriteLine("4. Всі записи");
            Console.WriteLine("5. Записи пацієнта");
            Console.WriteLine("6. Записи лікаря");
            Console.WriteLine("7. Майбутні записи");
            Console.WriteLine("8. Скасувати всі записи пацієнта");
            Console.WriteLine("9. За типом прийому");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                    Console.Write("ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int pId))
                    {
                        Console.Write("ID лікаря: ");
                        if (int.TryParse(Console.ReadLine(), out int dId))
                        {
                            Console.WriteLine("Тип прийому: 1 - Звичайний, 2 - Терміновий, 3 - Консультація спеціаліста");
                            if (int.TryParse(Console.ReadLine(), out int tChoice))
                            {
                                if (tChoice == 2)
                                {
                                    Console.Write("Причина терміновості: ");
                                    string note = Console.ReadLine() ?? "";
                                    clinic.Appointments.BookUrgent(pId, dId, DateTime.Now.AddHours(1), note);
                                }
                                else if (tChoice == 3)
                                {
                                    Console.Write("Тема консультації: ");
                                    string topic = Console.ReadLine() ?? "";
                                    clinic.Appointments.BookSpecialist(pId, dId, DateTime.Now.AddHours(1), topic);
                                }
                                else
                                {
                                    clinic.Appointments.Book(pId, dId, DateTime.Now.AddHours(1));
                                }
                            }
                        }
                    }
                    break;
                case 2:
                    Console.Write("ID запису: ");
                    if (int.TryParse(Console.ReadLine(), out int aId))
                    {
                        Console.Write("Причина скасування: ");
                        string reason = Console.ReadLine() ?? "";
                        clinic.Appointments.Cancel(aId, reason);
                    }
                    break;
                case 3:
                    Console.Write("ID запису: ");
                    if (int.TryParse(Console.ReadLine(), out int compId))
                    {
                        clinic.Appointments.Complete(compId);
                    }
                    break;
                case 4:
                    clinic.Appointments.DisplayList(clinic.Appointments.GetAll());
                    break;
                case 5:
                    Console.Write("ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int patId))
                    {
                        clinic.Appointments.DisplayList(clinic.Appointments.GetByPatient(patId));
                    }
                    break;
                case 6:
                    Console.Write("ID лікаря: ");
                    if (int.TryParse(Console.ReadLine(), out int docId))
                    {
                        clinic.Appointments.DisplayList(clinic.Appointments.GetByDoctor(docId));
                    }
                    break;
                case 7:
                    clinic.Appointments.DisplayList(clinic.Appointments.GetUpcoming());
                    break;
                case 8:
                    Console.Write("ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int cancelPatId))
                    {
                        Console.Write("Причина (Enter — без причини): ");
                        string reason = Console.ReadLine() ?? "";
                        Appointment[] patAppointments = clinic.Appointments.GetByPatient(cancelPatId);
                        int cancelledCount = clinic.Appointments.CancelAll(patAppointments, reason);
                        Console.WriteLine($"Скасовано записів: {cancelledCount}");
                    }
                    break;
                case 9:
                    Console.WriteLine("1. Термінові");
                    Console.WriteLine("2. Консультації спеціаліста");
                    Console.WriteLine("3. Звичайні");
                    Console.Write("Оберіть підтип: ");
                    if (int.TryParse(Console.ReadLine(), out int typeChoice))
                    {
                        switch (typeChoice)
                        {
                            case 1:
                                clinic.Appointments.DisplayList(clinic.Appointments.GetUrgent());
                                break;
                            case 2:
                                clinic.Appointments.DisplayList(clinic.Appointments.GetSpecialist());
                                break;
                            case 3:
                                clinic.Appointments.DisplayList(clinic.Appointments.GetRegular());
                                break;
                            default:
                                Console.WriteLine("Невірний вибір.");
                                break;
                        }
                    }
                    break;
                case 0:
                    return;
            }
        }
    }

    private static void MedicalRecordsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n— Медична картка ———————————————————");
            Console.WriteLine("1. Переглянути картку пацієнта");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                    Console.Write("ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int viewId))
                    {
                        clinic.MedicalRecords.DisplayPatientSummary(viewId);
                    }
                    break;
                case 0:
                    return;
            }
        }
    }

    private static void BillingMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n— Рахунки ————————————————————————");
            Console.WriteLine("1. Борги пацієнта");
            Console.WriteLine("2. Всі неоплачені записи");
            Console.WriteLine("3. Оплатити запис");
            Console.WriteLine("4. Загальний борг клініки");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                    Console.Write("ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int patientId))
                    {
                        IPayable[] unpaid = clinic.Billing.GetUnpaidByPatient(patientId);
                        Console.WriteLine($"Неоплачені записи пацієнта #{patientId}:");
                        clinic.Billing.DisplayUnpaid(unpaid);
                        decimal debt = clinic.Billing.GetPatientDebt(patientId);
                        Console.WriteLine($"Борг: {debt.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    }
                    break;
                case 2:
                    IPayable[] allUnpaid = clinic.Billing.GetAllUnpaid();
                    clinic.Billing.DisplayUnpaid(allUnpaid);
                    break;
                case 3:
                    Console.Write("ID запису для оплати: ");
                    if (int.TryParse(Console.ReadLine(), out int appId))
                    {
                        bool success = clinic.Billing.PayAppointment(appId);
                        
                        if (success)
                        {
                            Console.WriteLine($"Запис [{appId}] оплачено.");
                        }
                        else
                        {
                            Console.WriteLine("Не вдалося оплатити: запис не знайдено, вже оплачено або скасовано.");
                        }
                    }
                    break;
                case 4:
                    decimal totalDebt = clinic.Billing.GetTotalDebt();
                    Console.WriteLine($"Загальний борг по клініці: {totalDebt.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    break;
                case 0:
                    return;
            }
        }
    }

    private static void ShowReport(Clinic clinic)
    {
        Console.WriteLine("\n— Звіт ————————————————————————————");
        Console.WriteLine($"Всього пацієнтів: {clinic.Patients.Count}");
        Console.WriteLine($"Всього лікарів: {clinic.Doctors.Count}");
        Console.WriteLine($"Всього записів: {clinic.Appointments.Count}");
        Console.WriteLine($"Загальний борг клініки: {clinic.Billing.GetTotalDebt().ToString("F2", CultureInfo.InvariantCulture)} грн");
    }

    private static void WaitingRoomMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Черга ───────────────────────");
            Console.WriteLine("1. Додати пацієнта до черги");
            Console.WriteLine("2. Прийняти першого");
            Console.WriteLine("3. Хто перший?");
            Console.WriteLine("4. Переглянути всю чергу");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                    Console.Write("ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int patientId))
                    {
                        var patient = clinic.Patients.FindById(patientId);
                        if (patient != null)
                        {
                            clinic.WaitingRoom.Enqueue(patient);
                            Console.WriteLine($"Пацієнта {patient.FullName} додано до черги.");
                        }
                        else
                        {
                            Console.WriteLine("Пацієнта не знайдено.");
                        }
                    }
                    else
                    {
                        Console.WriteLine("Некоректний ID.");
                    }
                    break;
                case 2:
                    try
                    {
                        var patient = clinic.WaitingRoom.Dequeue();
                        Console.WriteLine($"Прийнято: {patient.FullName}. У черзі лишилось: {clinic.WaitingRoom.Count}");
                    }
                    catch (InvalidOperationException ex)
                    {
                        clinic.Logger.LogWarning($"Помилка введення: {ex.Message}");
                        Console.WriteLine($"Помилка: {ex.Message}");
                    }
                    break;
                case 3:
                    try
                    {
                        var patient = clinic.WaitingRoom.Peek();
                        Console.WriteLine($"Перший у черзі: {patient.FullName}");
                    }
                    catch (InvalidOperationException ex)
                    {
                        clinic.Logger.LogWarning($"Помилка введення: {ex.Message}");
                        Console.WriteLine($"Помилка: {ex.Message}");
                    }
                    break;
                case 4:
                    var array = clinic.WaitingRoom.ToArray();
                    if (array.Length == 0)
                    {
                        Console.WriteLine("Черга порожня.");
                    }
                    else
                    {
                        Console.WriteLine("Список пацієнтів у черзі:");
                        for (int i = 0; i < array.Length; i++)
                        {
                            Console.WriteLine($"{i + 1}. {array[i].FullName}");
                        }
                    }
                    break;
                case 0:
                    return;
            }
        }
    }

    private static void ReportsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Звіти ───────────────────────");
            Console.WriteLine("1. Статистика за спеціальностями");
            Console.WriteLine("2. Найзавантаженіший лікар");
            Console.WriteLine("3. Пацієнти з кількома візитами");
            Console.WriteLine("4. Топ-3 лікарів за виручкою");
            Console.WriteLine("5. Чи є термінові записи");
            Console.WriteLine("6. Активні спеціальності");
            Console.WriteLine("7. Виручка по місяцях");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                    foreach (SpecialityReport report in clinic.Reports.GetSpecialityStats()) Console.WriteLine(report);
                    break;
                case 2:
                    Console.WriteLine(clinic.Reports.FindBusiestDoctorName() ?? "немає лікарів");
                    break;
                case 3:
                    Console.Write("Мінімальна кількість візитів: ");
                    if (int.TryParse(Console.ReadLine(), out int minVisits) && minVisits >= 0)
                    {
                        foreach (string patientName in clinic.Reports.GetPatientsWithMultipleVisits(minVisits)) Console.WriteLine(patientName);
                    }
                    break;
                case 4:
                {
                    int rank = 1;
                    foreach (DoctorStats doctor in clinic.Reports.GetTopEarners(3))
                    {
                        Console.WriteLine($"  {rank++}. {doctor.FullName} — {doctor.TotalRevenue.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    }
                    break;
                }
                case 5:
                    Console.WriteLine(clinic.Reports.HasAnyUrgentAppointments() ? "Так" : "Ні");
                    break;
                case 6:
                    foreach (Speciality speciality in clinic.Reports.GetActiveSpecialities()) Console.WriteLine(ClinicFormatter.FormatSpeciality(speciality));
                    break;
                case 7:
                    foreach (var month in clinic.Reports.GetMonthlyRevenue())
                    {
                        Console.WriteLine($"{month.Year}/{month.Month.ToString("D2", CultureInfo.InvariantCulture)} — {month.Total.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    }
                    break;
                case 0:
                    return;
            }
        }
    }

    private static void FunctionalMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Фільтри ─────────────────────");
            Console.WriteLine("1. Неоплачені прийоми і їх загальна сума");
            Console.WriteLine("2. Майбутні записи дорожчі за N грн");
            Console.WriteLine("3. Повнолітні пацієнти");
            Console.WriteLine("4. Лікарі з хоч одним записом");
            Console.WriteLine("5. Термінові і майбутні");
            Console.WriteLine("6. Термінові або прострочені");
            Console.WriteLine("7. Дві дії над кожним записом");
            Console.WriteLine("8. Повний пайплайн: фільтр → дія");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                {
                    Appointment[] unpaid = clinic.Appointments.GetAll().Unpaid().ToArray();
                    if (unpaid.Length == 0)
                    {
                        Console.WriteLine("Неоплачених записів немає.");
                    }
                    else
                    {
                        foreach (Appointment a in unpaid)
                        {
                            Console.WriteLine(a);
                        }
                    }
                    Console.WriteLine($"Загальна сума: {unpaid.TotalCost().ToString("F2", CultureInfo.InvariantCulture)} грн");
                    break;
                }
                case 2:
                {
                    Console.Write("Поріг, грн: ");
                    if (decimal.TryParse(Console.ReadLine(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal minCost))
                    {
                        Appointment[] expensive = clinic.Appointments.GetAll().Upcoming().CostAbove(minCost).ToArray();
                        if (expensive.Length == 0)
                        {
                            Console.WriteLine("Записів не знайдено.");
                        }
                        else
                        {
                            foreach (Appointment a in expensive)
                            {
                                Console.WriteLine(a);
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("Некоректна сума.");
                    }
                    break;
                }
                case 3:
                {
                    Patient[] adults = clinic.Patients.GetAll().Adults().ToArray();
                    if (adults.Length == 0)
                    {
                        Console.WriteLine("Повнолітніх пацієнтів не знайдено.");
                    }
                    else
                    {
                        foreach (Patient p in adults)
                        {
                            Console.WriteLine(p);
                        }
                    }
                    break;
                }
                case 4:
                {
                    Doctor[] doctors = clinic.Doctors.GetAll().WithAppointments(clinic.Appointments.GetAll()).ToArray();
                    if (doctors.Length == 0)
                    {
                        Console.WriteLine("Лікарів із записами не знайдено.");
                    }
                    else
                    {
                        foreach (Doctor d in doctors)
                        {
                            Console.WriteLine(d);
                        }
                    }
                    break;
                }
                case 5:
                {
                    AppointmentFilter filter = new AppointmentFilter()
                        .Add(a => a is UrgentAppointment)
                        .And(a => a.IsUpcoming);
                    Appointment[] results = filter.Apply(clinic.Appointments.GetAll()).ToArray();
                    if (results.Length == 0)
                    {
                        Console.WriteLine("Записів не знайдено.");
                    }
                    else
                    {
                        foreach (Appointment a in results)
                        {
                            Console.WriteLine(a);
                        }
                    }
                    break;
                }
                case 6:
                {
                    AppointmentFilter filter = new AppointmentFilter()
                        .Add(a => a is UrgentAppointment)
                        .Or(a => a.ScheduledAt < DateTime.Now && !a.IsCancelled && !a.IsPaid);
                    Appointment[] results = filter.Apply(clinic.Appointments.GetAll()).ToArray();
                    if (results.Length == 0)
                    {
                        Console.WriteLine("Записів не знайдено.");
                    }
                    else
                    {
                        foreach (Appointment a in results)
                        {
                            Console.WriteLine(a);
                        }
                    }
                    break;
                }
                case 7:
                {
                    Appointment[] all = clinic.Appointments.GetAll();
                    if (all.Length == 0)
                    {
                        Console.WriteLine("Записів немає.");
                        break;
                    }
                    AppointmentProcessor processor = new AppointmentProcessor()
                        .Combine(
                            a => Console.WriteLine(a),
                            a => clinic.Logger.LogInfo($"Оброблено запис #{a.Id}: {a.GetDescription()}")
                        );
                    processor.Execute(all);
                    break;
                }
                case 8:
                {
                    clinic.Pipeline.Reset();
                    int count = clinic.Pipeline
                        .Filter(a => !a.IsPaid && !a.IsCancelled)
                        .Filter(a => a.IsUpcoming)
                        .Then(a => Console.WriteLine(a))
                        .Then(a => clinic.Logger.LogInfo($"Pipeline: запис #{a.Id} ({a.GetCost().ToString("F2", CultureInfo.InvariantCulture)} грн)"))
                        .Execute(clinic.Appointments.GetAll());
                    Console.WriteLine($"Оброблено: {count} записів.");
                    break;
                }
                case 0:
                    return;
            }
        }
    }

    private static void AnalyticsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Аналітика ───────────────────");
            Console.WriteLine("1. Лікарі за навантаженням");
            Console.WriteLine("2. Лікарі за виручкою");
            Console.WriteLine("3. Лікарі за іменем");
            Console.WriteLine("4. Пацієнти за кількістю візитів");
            Console.WriteLine("5. Пацієнти за витратами");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice)) continue;

            switch (choice)
            {
                case 1:
                {
                    List<DoctorStats> doctors = CollectDoctorStats(clinic);
                    doctors.Sort();
                    foreach (DoctorStats ds in doctors)
                    {
                        Console.WriteLine(ds);
                    }
                    break;
                }
                case 2:
                {
                    List<DoctorStats> doctors = CollectDoctorStats(clinic);
                    doctors.Sort(new DoctorStatsByRevenue());
                    foreach (DoctorStats ds in doctors)
                    {
                        Console.WriteLine(ds);
                    }
                    break;
                }
                case 3:
                {
                    List<DoctorStats> doctors = CollectDoctorStats(clinic);
                    doctors.Sort(new DoctorStatsByName());
                    foreach (DoctorStats ds in doctors)
                    {
                        Console.WriteLine(ds);
                    }
                    break;
                }
                case 4:
                {
                    List<PatientStats> patients = CollectPatientStats(clinic);
                    patients.Sort();
                    foreach (PatientStats ps in patients)
                    {
                        Console.WriteLine(ps);
                    }
                    break;
                }
                case 5:
                {
                    List<PatientStats> patients = CollectPatientStats(clinic);
                    patients.Sort(new PatientStatsBySpent());
                    foreach (PatientStats ps in patients)
                    {
                        Console.WriteLine(ps);
                    }
                    break;
                }
                case 0:
                    return;
            }
        }
    }

    private static List<DoctorStats> CollectDoctorStats(Clinic clinic)
    {
        List<DoctorStats> list = new List<DoctorStats>();
        foreach (DoctorStats stats in clinic.Analytics.ComputeDoctorStats())
        {
            list.Add(stats);
        }
        return list;
    }

    private static List<PatientStats> CollectPatientStats(Clinic clinic)
    {
        List<PatientStats> list = new List<PatientStats>();
        foreach (PatientStats stats in clinic.Analytics.ComputePatientStats())
        {
            list.Add(stats);
        }
        return list;
    }

    private static void TreatmentPlansMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Плани лікування ────────────────────");
            Console.WriteLine("1. Показати всі плани");
            Console.WriteLine("2. Додати план лікування");
            Console.WriteLine("3. Плани пацієнта");
            Console.WriteLine("4. Активувати план");
            Console.WriteLine("5. Завершити план");
            Console.WriteLine("6. Скасувати план");
            Console.WriteLine("7. Інформація про тип TreatmentPlan");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");

            if (!int.TryParse(Console.ReadLine(), out int choice))
            {
                continue;
            }

            switch (choice)
            {
                case 1:
                {
                    TreatmentPlan[] plans = clinic.TreatmentPlans.GetAll();
                    if (plans.Length == 0)
                    {
                        Console.WriteLine("Планів лікування немає.");
                    }
                    else
                    {
                        for (int i = 0; i < plans.Length; i++)
                        {
                            Console.WriteLine(plans[i]);
                        }
                    }
                    break;
                }
                case 2:
                {
                    TreatmentPlan newPlan = FormBuilder.Build<TreatmentPlan>();
                    if (clinic.TreatmentPlans.Add(newPlan))
                    {
                        Console.WriteLine("План лікування успішно додано.");
                    }
                    break;
                }
                case 3:
                {
                    Console.Write("Введіть ID пацієнта: ");
                    if (int.TryParse(Console.ReadLine(), out int patientId))
                    {
                        TreatmentPlan[] patientPlans = clinic.TreatmentPlans.GetByPatient(patientId);
                        if (patientPlans.Length == 0)
                        {
                            Console.WriteLine("Планів для цього пацієнта не знайдено.");
                        }
                        else
                        {
                            for (int i = 0; i < patientPlans.Length; i++)
                            {
                                Console.WriteLine(patientPlans[i]);
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("Невірний ID.");
                    }
                    break;
                }
                case 4:
                {
                    Console.Write("Введіть ID плану: ");
                    if (int.TryParse(Console.ReadLine(), out int planId))
                    {
                        TreatmentPlan? plan = clinic.TreatmentPlans.GetById(planId);
                        if (plan == null)
                        {
                            Console.WriteLine("План не знайдено.");
                        }
                        else
                        {
                            if (plan.Activate())
                            {
                                Console.WriteLine("План успішно активовано.");
                            }
                            else
                            {
                                Console.WriteLine($"Неможливо активувати план зі статусом {plan.Status}.");
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("Невірний ID.");
                    }
                    break;
                }
                case 5:
                {
                    Console.Write("Введіть ID плану: ");
                    if (int.TryParse(Console.ReadLine(), out int planId))
                    {
                        TreatmentPlan? plan = clinic.TreatmentPlans.GetById(planId);
                        if (plan == null)
                        {
                            Console.WriteLine("План не знайдено.");
                        }
                        else
                        {
                            if (clinic.TreatmentPlans.Complete(planId))
                            {
                                Console.WriteLine("План успішно завершено.");
                            }
                            else
                            {
                                Console.WriteLine($"Неможливо завершити план зі статусом {plan.Status}.");
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("Невірний ID.");
                    }
                    break;
                }
                case 6:
                {
                    Console.Write("Введіть ID плану: ");
                    if (int.TryParse(Console.ReadLine(), out int planId))
                    {
                        TreatmentPlan? plan = clinic.TreatmentPlans.GetById(planId);
                        if (plan == null)
                        {
                            Console.WriteLine("План не знайдено.");
                        }
                        else
                        {
                            if (plan.Cancel())
                            {
                                Console.WriteLine("План успішно скасовано.");
                            }
                            else
                            {
                                Console.WriteLine($"Неможливо скасувати план зі статусом {plan.Status}.");
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("Невірний ID.");
                    }
                    break;
                }
                case 7:
                {
                    ModelValidator.PrintInfo(typeof(TreatmentPlan));
                    break;
                }
                case 0:
                    return;
                default:
                    Console.WriteLine("Невідомий пункт меню.");
                    break;
            }
        }
    }
}

