using Floris.Services;

namespace Floris.Tests;

/// <summary>Тесты хеширования паролей (<see cref="PasswordService"/>): пароли не хранятся в открытом виде.</summary>
public class PasswordServiceTests
{
    private readonly PasswordService _service = new();

    [Fact(DisplayName = "Пароль: в хеше нет самого пароля")]
    public void Hash_DoesNotContainPlainPassword()
    {
        var hash = _service.Hash("Secret123");

        Assert.DoesNotContain("Secret123", hash);
    }

    [Fact(DisplayName = "Пароль: один и тот же пароль даёт разные хеши (соль)")]
    public void Hash_SamePasswordTwice_GivesDifferentHashes()
    {
        var first = _service.Hash("Secret123");
        var second = _service.Hash("Secret123");

        Assert.NotEqual(first, second);
    }

    [Fact(DisplayName = "Пароль: правильный пароль проходит проверку")]
    public void Verify_CorrectPassword_Succeeds()
    {
        var hash = _service.Hash("Secret123");

        Assert.Equal(PasswordCheckResult.Success, _service.Verify(hash, "Secret123"));
    }

    [Theory(DisplayName = "Пароль: неверный пароль не проходит проверку")]
    [InlineData("secret123")]
    [InlineData("Secret124")]
    [InlineData("")]
    public void Verify_WrongPassword_Fails(string attempt)
    {
        var hash = _service.Hash("Secret123");

        Assert.Equal(PasswordCheckResult.Failed, _service.Verify(hash, attempt));
    }
}
