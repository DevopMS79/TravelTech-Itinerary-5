using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class EmailSettingsModel
{
    public string SmtpHost { get; set; } = "";

    public int SmtpPort { get; set; } = 587;

    public string SmtpUsername { get; set; } = "";

    public string SmtpPassword { get; set; } = "";

    public bool UseSsl { get; set; } = true;

    public string FromEmail { get; set; } = "";

    public string FromDisplayName { get; set; } = "";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SmtpHost) &&
        !string.IsNullOrWhiteSpace(FromEmail);
}