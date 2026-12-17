using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Security;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class OAuthStateTokensTests
{
    [Fact]
    public void NewState_HasUrlSafe256BitEntropy()
    {
        var one = OAuthStateTokens.NewState();
        var two = OAuthStateTokens.NewState();

        Assert.Equal(43, one.Length);
        Assert.Equal(43, two.Length);
        Assert.NotEqual(one, two);
        Assert.All(one, c =>
            Assert.True(char.IsAsciiLetterOrDigit(c) || c is '-' or '_'));
    }

    [Fact]
    public void Hash_IsDeterministicAndDifferentPerState()
    {
        var a = OAuthStateTokens.NewState();
        var b = OAuthStateTokens.NewState();

        Assert.Equal(64, OAuthStateTokens.Hash(a).Length);
        Assert.Equal(OAuthStateTokens.Hash(a), OAuthStateTokens.Hash(a));
        Assert.NotEqual(OAuthStateTokens.Hash(a), OAuthStateTokens.Hash(b));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("https://example.com/")]
    public void MalformedState_IsRejected(string input)
    {
        Assert.Throws<BusinessRuleException>(() =>
            OAuthStateTokens.Hash(input));
    }
}
