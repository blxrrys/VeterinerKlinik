using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";

    // MCP Inspector gibi araçlar bu anahtarla giriş yapar.
    public string ApiKey { get; set; } = "";
}
