using System.Collections.Generic;

namespace TravelTech.Shared.Models;

public class TemplateInfo
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";
}

public static class TemplateCatalog
{
    // Only one template exists right now - the layout built throughout
    // this project (agency header, passengers, flight cards, e-ticket
    // details, fare summary). Add new entries here as templates are
    // built; nothing else needs to change to make them selectable.
    public static readonly List<TemplateInfo> Templates = new()
    {
        new TemplateInfo
        {
            Id = "Standard",
            Name = "Standard",
            Description = "Default itinerary layout with agency branding, flight cards, and fare summary."
        }
    };

    public static TemplateInfo GetById(string id) =>
        Templates.Find(t => t.Id == id) ?? Templates[0];
}