using Huskety.Server.Application.Accounts;

namespace Huskety.Server.Tests;

public sealed class OneTimePasswordTests
{
    [Fact]
    public void Alphabet_EntsprichtFestlegungen()
    {
        Assert.Equal("ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789", OneTimePassword.Alphabet);
    }

    [Theory]
    [InlineData('0')]
    [InlineData('O')]
    [InlineData('o')]
    [InlineData('1')]
    [InlineData('I')]
    [InlineData('i')]
    [InlineData('l')]
    [InlineData('L')]
    public void Alphabet_VerwechselbaresZeichen_IstNichtEnthalten(char confusable)
    {
        Assert.DoesNotContain(confusable, OneTimePassword.Alphabet);
    }

    [Fact]
    public void Generate_Aufruf_NutztNurZeichenAusDemAlphabet()
    {
        var password = OneTimePassword.Generate();

        Assert.Equal(16, password.Length);
        Assert.All(password, character => Assert.Contains(character, OneTimePassword.Alphabet));
    }
}
