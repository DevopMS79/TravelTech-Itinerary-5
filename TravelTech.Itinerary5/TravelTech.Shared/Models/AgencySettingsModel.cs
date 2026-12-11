namespace TravelTech.Shared.Models;

public enum LogoAlignment
{
    Left,
    //Center,
    Right
}

public class AgencySettingsModel
{
    public string AgencyName { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";

    // Absolute path to a copy of the logo kept in our own settings
    // folder (see GeneralSettingsView.LogoBrowseButton_Click) - not the
    // original file the user picked it from, since that could move or
    // be deleted later.
    public string LogoFilePath { get; set; } = "";

    public LogoAlignment LogoAlignment { get; set; } = LogoAlignment.Left;
}