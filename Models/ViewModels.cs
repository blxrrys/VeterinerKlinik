using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Şifreler aynı olmalıdır.")]
    [Display(Name = "Şifre tekrar")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";
}

public class VeterinarianFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Uzmanlık zorunludur.")]
    [Display(Name = "Uzmanlık")]
    public string Specialty { get; set; } = "";

    [Display(Name = "Verebildiği hizmetler")]
    public List<int> ServiceIds { get; set; } = new();
}

public class AppointmentFormViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Hekim seçin.")]
    [Display(Name = "Veteriner hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat seçin.")]
    [Display(Name = "Tarih ve saat")]
    public DateTime StartAt { get; set; }
}

public class SlotDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = "";
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
}

public class OperationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public int? Id { get; set; }

    public static OperationResult Ok(string message, int? id = null) =>
        new() { Success = true, Message = message, Id = id };

    public static OperationResult Fail(string message) =>
        new() { Success = false, Message = message };
}
