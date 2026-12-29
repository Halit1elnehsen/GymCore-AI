namespace GymCore.Application.Members;

public sealed record MemberInput(string FullName, string? Phone, string? Email);

public sealed record MemberDto(long Id, string FullName, string? Phone, string? Email, bool IsActive);

public enum MemberStatusFilter { All, Active, Inactive }
