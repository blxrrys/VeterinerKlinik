using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public enum AppointmentStatus
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3
}

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [Display(Name = "Klinik adı")]
    public string Name { get; set; } = "";

    [Display(Name = "Adres")]
    public string Address { get; set; } = "";

    [Display(Name = "Telefon")]
    public string Phone { get; set; } = "";

    [Display(Name = "Açılış")]
    public TimeOnly OpenTime { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly CloseTime { get; set; }

    [Display(Name = "Çalışma günleri")]
    public string WorkingDays { get; set; } = "Pazartesi-Cuma";
}

public class ClinicService
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [Display(Name = "Hizmet")]
    public string Name { get; set; } = "";

    [Display(Name = "Açıklama")]
    public string Description { get; set; } = "";

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret geçersiz.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }
}

public class Veterinarian
{
    public int Id { get; set; }

    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [Display(Name = "Uzmanlık")]
    public string Specialty { get; set; } = "";

    public ICollection<VeterinarianService> Services { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
}

public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ClinicServiceId { get; set; }
    public ClinicService? ClinicService { get; set; }
}

public class VeterinarianAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly EndTime { get; set; }
}

public class Pet
{
    public int Id { get; set; }

    public string OwnerId { get; set; } = "";
    public ApplicationUser? Owner { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = "";

    [Display(Name = "Irk")]
    public string Breed { get; set; } = "";

    [Display(Name = "Doğum tarihi")]
    public DateOnly BirthDate { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0,1 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    public string? PhotoPath { get; set; }

    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();
}

public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [Display(Name = "Aşı")]
    public string VaccineName { get; set; } = "";

    [Display(Name = "Yapıldığı tarih")]
    public DateOnly AppliedDate { get; set; }

    [Display(Name = "Sonraki doz")]
    public DateOnly? NextDoseDate { get; set; }
}

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int ClinicServiceId { get; set; }
    public ClinicService? ClinicService { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    public ExaminationNote? ExaminationNote { get; set; }
}

public class ExaminationNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [Display(Name = "Muayene notu")]
    public string Note { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}
