using System.Net.Mail;
using GymCore.Domain.Common;

namespace GymCore.Domain.Members;

public sealed class Member
{
    private Member() { }

    public long Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Member Create(string fullName, string? phone, string? email, DateTimeOffset now)
    {
        ValidateFullName(fullName);
        var member = new Member { CreatedAt = now.ToUniversalTime(), IsActive = true };
        member.SetContact(fullName, phone, email);
        return member;
    }

    public void UpdateContact(string fullName, string? phone, string? email) => SetContact(fullName, phone, email);

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private void SetContact(string fullName, string? phone, string? email)
    {
        ValidateFullName(fullName);
        FullName = fullName.Trim();
        Phone = NormalizePhone(phone);
        Email = NormalizeEmail(email);
    }

    private static void ValidateFullName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 120)
            throw new DomainException("member.full_name.invalid");
    }

    private static string? NormalizePhone(string? phone)
    {
        var value = NormalizeOptional(phone);
        if (value is null) return null;
        if (value.Length > 30 || !value.Any(char.IsAsciiDigit) || value.Any(c => !char.IsAsciiDigit(c) && !"+ -()".Contains(c)))
            throw new DomainException("member.phone.invalid");
        return value;
    }

    private static string? NormalizeEmail(string? email)
    {
        var value = NormalizeOptional(email);
        if (value is null) return null;
        if (value.Length > 254 || value.Contains('\r') || value.Contains('\n'))
            throw new DomainException("member.email.invalid");
        try
        {
            if (new MailAddress(value).Address != value)
                throw new DomainException("member.email.invalid");
        }
        catch (FormatException)
        {
            throw new DomainException("member.email.invalid");
        }
        return value;
    }

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
