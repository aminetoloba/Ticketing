using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ticketing.Infrastructure.Notifications;

public class EmailSettings
{
    public const string SectionName = "Email";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool UseSsl { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "no-reply@ticketing.local";
    public string FromName { get; set; } = "Ticketing";
}

public class FrontendSettings
{
    public const string SectionName = "Frontend";

    // Sert à construire le lien des billets dans l'e-mail
    public string BaseUrl { get; set; } = "http://localhost:4200";
}
