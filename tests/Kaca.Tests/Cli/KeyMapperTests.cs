using Kaca.Cli.App;
using Kaca.Core.Game;

namespace Kaca.Tests.Cli;

public sealed class KeyMapperTests
{
    [Theory]
    [InlineData(ConsoleKey.UpArrow, GameCommand.Up)]
    [InlineData(ConsoleKey.W, GameCommand.Up)]
    [InlineData(ConsoleKey.DownArrow, GameCommand.Down)]
    [InlineData(ConsoleKey.S, GameCommand.Down)]
    [InlineData(ConsoleKey.LeftArrow, GameCommand.Left)]
    [InlineData(ConsoleKey.A, GameCommand.Left)]
    [InlineData(ConsoleKey.RightArrow, GameCommand.Right)]
    [InlineData(ConsoleKey.D, GameCommand.Right)]
    [InlineData(ConsoleKey.P, GameCommand.Pause)]
    [InlineData(ConsoleKey.R, GameCommand.Restart)]
    [InlineData(ConsoleKey.Escape, GameCommand.Back)]
    [InlineData(ConsoleKey.Enter, GameCommand.Confirm)]
    [InlineData(ConsoleKey.Q, GameCommand.Quit)]
    public void MapiraTipkoVUstrezenUkaz(ConsoleKey key, GameCommand expected)
    {
        var info = new ConsoleKeyInfo('\0', key, shift: false, alt: false, control: false);
        Assert.Equal(expected, KeyMapper.Map(info));
    }

    [Theory]
    [InlineData(ConsoleKey.Z)]
    [InlineData(ConsoleKey.F1)]
    [InlineData(ConsoleKey.Spacebar)]
    [InlineData(ConsoleKey.Tab)]
    public void NeznaneTipke_SeIgnorirajo(ConsoleKey key)
    {
        var info = new ConsoleKeyInfo('\0', key, shift: false, alt: false, control: false);
        Assert.Equal(GameCommand.None, KeyMapper.Map(info));
    }

    [Fact]
    public void SmerniUkazi_DajoPravilnoSmer()
    {
        Assert.True(KeyMapper.TryGetDirection(GameCommand.Up, out var up));
        Assert.Equal(Direction.Up, up);
        Assert.True(KeyMapper.TryGetDirection(GameCommand.Down, out var down));
        Assert.Equal(Direction.Down, down);
        Assert.True(KeyMapper.TryGetDirection(GameCommand.Left, out var left));
        Assert.Equal(Direction.Left, left);
        Assert.True(KeyMapper.TryGetDirection(GameCommand.Right, out var right));
        Assert.Equal(Direction.Right, right);

        Assert.False(KeyMapper.TryGetDirection(GameCommand.Pause, out _));
        Assert.False(KeyMapper.TryGetDirection(GameCommand.None, out _));
        Assert.False(KeyMapper.TryGetDirection(GameCommand.Restart, out _));
    }

    [Fact]
    public void VelikeInMaleCrke_ImajoEnakUkaz()
    {
        var lower = new ConsoleKeyInfo('w', ConsoleKey.W, shift: false, alt: false, control: false);
        var upper = new ConsoleKeyInfo('W', ConsoleKey.W, shift: true, alt: false, control: false);
        Assert.Equal(KeyMapper.Map(lower), KeyMapper.Map(upper));
        Assert.Equal(GameCommand.Up, KeyMapper.Map(upper));
    }
}
