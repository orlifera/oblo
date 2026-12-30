using Oblo.Core;
using Xunit;

public sealed class CoreTests : IDisposable
{
    readonly string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    public void Dispose() { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    string File1 => Path.Combine(folder, "state.json");

    [Fact] public void TheDayIsADive()
    {
        Assert.Equal(4, Dive.At(9).Metres); Assert.Equal(Dive.At(0), Dive.At(24));
        double last = 0; for (double h = 9; h <= 24; h += 0.25) { var m = Dive.At(h).Metres; Assert.True(m >= last); last = m; }
        for (double h = -1; h <= 25; h += 0.1) { var (m, l) = Dive.At(h); Assert.InRange(m, Dive.Least, Dive.Most); Assert.InRange(l, 0.1, 1); }
    }
    [Fact] public void NoJumps() { for (int i = 0; i < 24 * 60; i++) Assert.True(Math.Abs(Dive.At(i / 60.0).Metres - Dive.At((i + 1) / 60.0).Metres) < 0.5); }
    [Fact] public void Hour() => Assert.Equal(13.5, Dive.Hour(new DateTime(2026, 6, 1, 13, 30, 0)));

    [Fact] public void ADepthPickedByHandIsLitAsIfByDay()
    {
        var s = new AppState { Depth = 18 }; Assert.Equal((18, 0.7), s.At(3)); Assert.Equal(s.At(3), s.At(12));
        Assert.Equal((45, 0.25), new AppState { Depth = 45 }.At(12)); Assert.Equal(Dive.At(20), new AppState().At(20));
    }
    [Fact] public void ADepthOutOfRangeIsPulledBack()
    {
        Assert.Equal(45, new AppState { Depth = 4000 }.At(0).Metres); Assert.Equal(3, new AppState { Depth = -2 }.At(0).Metres); Assert.Equal(3, Dive.Within(double.NaN));
    }

    [Theory]
    [InlineData(false, false, true, false, false, 20)]
    [InlineData(true, false, true, false, false, 12)]
    [InlineData(true, true, true, false, false, 0)]
    [InlineData(true, true, false, false, false, 12)] // switched off by the user: energy saver changes nothing
    [InlineData(false, false, true, true, false, 0)]
    [InlineData(false, false, true, false, true, 2)]
    [InlineData(true, true, true, false, true, 0)]
    public void Rate(bool battery, bool saver, bool still, bool noAnimations, bool noCard, double want) => Assert.Equal(want, Pace.Rate(battery, saver, still, noAnimations, noCard));

    static readonly Box desk = new(0, 0, 1920, 1032);
    [Fact] public void OneWindowOverEverythingHidesTheSea() { Assert.True(desk.HiddenBy([desk])); Assert.True(desk.HiddenBy([new(-8, -8, 1928, 1040)])); }
    [Fact] public void NothingOrLittleDoesNot()
    {
        Assert.False(desk.HiddenBy([])); Assert.False(desk.HiddenBy([new(100, 100, 1500, 900)])); Assert.False(desk.HiddenBy([new(0, 0, 1880, 1032)]));
        Assert.False(desk.HiddenBy([new(1920, 0, 3840, 1032)])); // on the display next to it
    }
    [Fact] public void TwoWindowsSideBySideHideItTogether()
    {
        Assert.True(desk.HiddenBy([new(0, 0, 960, 1032), new(960, 0, 1920, 1032)])); Assert.True(desk.HiddenBy([new(0, 0, 959, 1032), new(961, 0, 1920, 1032)]));
        Assert.False(desk.HiddenBy([new(0, 0, 960, 1032), new(960, 0, 1920, 516)])); Assert.False(desk.HiddenBy([new(0, 0, 960, 1032), new(0, 0, 960, 1032)]));
    }
    [Fact] public void PiecesAddUp()
    {
        var a = new Box(0, 0, 100, 100); var hole = new Box(20, 30, 60, 50); var rest = a.Without(hole).ToList();
        Assert.Equal(4, rest.Count); Assert.Equal(a.Area - hole.Area, rest.Sum(r => r.Area)); Assert.All(rest, r => Assert.Equal([r], r.Without(hole)));
        Assert.Empty(a.Without(a)); Assert.Equal([a], a.Without(new(200, 0, 300, 100))); Assert.Equal(0, new Box(5, 5, 5, 9).Area);
    }
    [Fact] public void OnTheLeftOfTheMainDisplay() => Assert.True(new Box(-1920, 200, 0, 1280).HiddenBy([new(-1928, 192, 8, 1288)]));

    [Fact] public void StoreRemembers()
    {
        new Store<AppState>(folder).Update(s => s with { Depth = 18 }); Assert.Equal(18, new Store<AppState>(folder).State.Depth);
        File.WriteAllText(File1, """{"fish":false}"""); Assert.Equal(new AppState { Fish = false }, new Store<AppState>(folder).State);
        new Store<AppState>(folder).Update(s => s with { Depth = 9 }); new Store<AppState>(folder).Update(s => s with { Depth = null }); Assert.Null(new Store<AppState>(folder).State.Depth);
    }
    [Fact] public void ADamagedFileIsKept()
    {
        Directory.CreateDirectory(folder); File.WriteAllText(File1, "oops"); var s = new Store<AppState>(folder); Assert.Equal(new AppState(), s.State);
        int told = 0; s.Changed += () => told++; s.Update(x => x with { Gauge = true }); s.Update(x => x with { Gauge = true }); Assert.Equal(1, told); // the same value again is not a change
        Assert.Equal("oops", File.ReadAllText(File1 + ".damaged")); Assert.True(new Store<AppState>(folder).State.Gauge);
    }
    [Fact] public void AnEmptySettingsFileKeepsEveryDefault() { Directory.CreateDirectory(folder); File.WriteAllText(File1, "{}"); Assert.Equal(new AppState(), new Store<AppState>(folder).State); }
}
