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
        },
        new TemplateInfo
        {
            Id = "Test1",
            Name = "Test 1 - Compact",
            Description = "Minimal single-column layout with small fonts - a quick at-a-glance summary."
        },
        new TemplateInfo
        {
            Id = "Test2",
            Name = "Test 2 - Branded",
            Description = "Bold colored header block with larger typography for a more branded look."
        },
        new TemplateInfo
        {
            Id = "Test3",
            Name = "Test 3 - Dense",
            Description = "Table-heavy layout maximizing information density with minimal whitespace."
        }
    };

    public static TemplateInfo GetById(string id) =>
        Templates.Find(t => t.Id == id) ?? Templates[0];
}