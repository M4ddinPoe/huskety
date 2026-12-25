using Huskety.Domain.Accounts;

namespace Huskety.Domain.Tests;

public sealed class AccountRulesTests
{
    [Theory]
    [InlineData("abc")]
    [InlineData("Maddin")]
    [InlineData("a.b_c-d")]
    [InlineData("abcdefghijklmnopqrstuvwxyz012345")]
    public void IsValidUserName_ErlaubteNamen_IstWahr(string name) =>
        Assert.True(AccountRules.IsValidUserName(name));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("abcdefghijklmnopqrstuvwxyz0123456")]
    [InlineData("mit leerzeichen")]
    [InlineData("name@host")]
    [InlineData("müller")]
    public void IsValidUserName_UngueltigeNamen_IstFalsch(string? name) =>
        Assert.False(AccountRules.IsValidUserName(name));

    [Fact]
    public void Normalize_GrossUndKleinschreibung_SindDerselbeName() =>
        Assert.Equal(User.Normalize("Maddin"), User.Normalize("maddin"));

    [Theory]
    [InlineData("123456789", false)]
    [InlineData("1234567890", true)]
    public void IsValidPassword_ZehnZeichenMindestens(string password, bool expected) =>
        Assert.Equal(expected, AccountRules.IsValidPassword(password));

    [Fact]
    public void Lock_ErneuertSicherheitsstempel()
    {
        var user = User.Create("anna", "hash", UserRole.User, DateTimeOffset.UtcNow);
        var stamp = user.SecurityStamp;

        user.Lock(DateTimeOffset.UtcNow);

        Assert.True(user.IsLocked);
        Assert.NotEqual(stamp, user.SecurityStamp);
    }
}
