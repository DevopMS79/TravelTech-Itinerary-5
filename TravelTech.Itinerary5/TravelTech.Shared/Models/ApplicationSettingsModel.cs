using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class ApplicationSettingsModel
{
    public AgencySettingsModel Agency { get; set; } = new();
    public BrandingSettingsModel Branding { get; set; } = new();
    public FareSettingsModel Fare { get; set; } = new();
    public EmailSettingsModel Email { get; set; } = new();
    public PdfSettingsModel Pdf { get; set; } = new();
    public TemplateSettingsModel Template { get; set; } = new();
    public LicensingSettingsModel License { get; set; } = new();

    public bool EnableDiagnosticLogging { get; set; } = false;
}
