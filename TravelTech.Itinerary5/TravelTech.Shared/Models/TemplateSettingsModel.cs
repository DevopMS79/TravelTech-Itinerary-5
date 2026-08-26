using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class TemplateSettingsModel
{
    // Matches TemplateCatalog.Templates[].Id - "Standard" is the only
    // template that exists right now (the layout built throughout this
    // whole project). Future templates just get added to that catalog
    // list; this field doesn't need to change shape.
    public string DefaultTemplateId { get; set; } = "Standard";
}