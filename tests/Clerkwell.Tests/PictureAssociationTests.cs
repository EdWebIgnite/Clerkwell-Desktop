using Clerkwell.Core.Files;

namespace Clerkwell.Tests;

/// <summary>Offering Clerkwell to Windows for pictures, and pictures handed over on the command line.</summary>
public sealed class PictureAssociationTests
{
    [Fact]
    public void Windows_starts_the_launcher_that_stays_put_through_updates()
    {
        var running = Path.Combine("Clerkwell", "current", "Clerkwell.exe");
        var launcher = Path.Combine("Clerkwell", "Clerkwell.exe");
        Assert.Equal(launcher, PictureAssociation.Launcher(running, p => p == launcher));
        Assert.Equal(running, PictureAssociation.Launcher(running, _ => false));
        var dev = Path.Combine("bin", "Debug", "Clerkwell.exe");
        Assert.Equal(dev, PictureAssociation.Launcher(dev, _ => true));
    }

    [Fact]
    public void Clerkwell_is_offered_for_each_kind_of_picture_and_taken_away_cleanly()
    {
        const string exe = @"C:\Users\Eddie\AppData\Local\Clerkwell\Clerkwell.exe";
        var entries = PictureAssociation.Entries(exe);
        Assert.Contains(entries, e => e.Key.EndsWith(@"shell\open\command", StringComparison.Ordinal) && e.Value == "\"" + exe + "\" \"%1\"");
        foreach (var extension in PictureAssociation.Extensions)
        {
            Assert.Contains(entries, e => e.Key == $@"Software\Classes\{extension}\OpenWithProgids" && e.Name == PictureAssociation.ProgId);
            Assert.Contains(entries, e => e.Key.EndsWith("FileAssociations", StringComparison.Ordinal) && e.Name == extension);
            Assert.Contains(PictureAssociation.ValuesToRemove, e => e.Key == $@"Software\Classes\{extension}\OpenWithProgids");
        }
        Assert.All(entries, e => Assert.StartsWith(@"Software\", e.Key, StringComparison.Ordinal));
        Assert.Contains(PictureAssociation.ValuesToRemove, e => e.Key == @"Software\RegisteredApplications");
    }

    [Fact]
    public void A_picture_on_the_command_line_is_found_and_anything_else_ignored()
    {
        Assert.Equal(@"C:\Shots\logo.png", PictureAssociation.PictureFrom(["--veloapp-updated", @"C:\Shots\brief.pdf", @"C:\Shots\logo.png"], _ => true));
        Assert.Null(PictureAssociation.PictureFrom([@"C:\Shots\gone.png"], _ => false));
        Assert.Null(PictureAssociation.PictureFrom([], _ => true));
    }
}
