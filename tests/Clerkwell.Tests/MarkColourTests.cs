using Clerkwell.Core.Tools;

namespace Clerkwell.Tests;

public sealed class MarkColourTests
{
    [Fact]
    public void The_wheel_is_white_in_the_middle_and_the_full_colour_at_the_edge()
    {
        Assert.Equal(new Rgb(255, 255, 255), MarkColour.OnWheel(0, 0, 0.5, pastel: false));
        Assert.Equal(new Rgb(255, 0, 0), MarkColour.OnWheel(0, 1, 0.5, pastel: false));
        var darker = MarkColour.OnWheel(0, 1, 0.25, pastel: false);
        Assert.True(darker.R < 200 && darker.G == 0);
    }

    [Fact]
    public void Pastel_colours_are_soft_and_light_but_keep_their_hue()
    {
        var pastelRed = MarkColour.OnWheel(0, 1, 0.5, pastel: true);
        var (h, s, l) = Colours.ToHsl(pastelRed);

        Assert.InRange(h, 0, 2);
        Assert.InRange(s, 0.5, 0.7);
        Assert.True(l >= 0.79);
        Assert.Equal(Math.Round(Colours.ToHsl(MarkColour.Blue).H), Math.Round(Colours.ToHsl(MarkColour.Pastel(MarkColour.Blue)).H), 0);
    }

    [Fact]
    public void A_pin_on_a_light_colour_gets_a_dark_number()
    {
        Assert.True(MarkColour.WantsDarkText(MarkColour.Yellow));
        Assert.True(MarkColour.WantsDarkText(MarkColour.OnWheel(200, 1, 0.5, pastel: true)));
        Assert.False(MarkColour.WantsDarkText(MarkColour.Red));
        Assert.False(MarkColour.WantsDarkText(MarkColour.Blue));
    }

    [Fact]
    public void Picked_colours_go_to_the_front_of_the_recent_ones_once()
    {
        var recent = MarkColour.Remember(MarkColour.Starting, MarkColour.Blue);

        Assert.Equal([MarkColour.Blue.Hex, MarkColour.Red.Hex, MarkColour.Yellow.Hex], recent);
        Assert.Equal(new Rgb(0x2A, 0x9D, 0x8F).Hex, MarkColour.Remember(recent, new Rgb(0x2A, 0x9D, 0x8F))[0]);
    }
}
