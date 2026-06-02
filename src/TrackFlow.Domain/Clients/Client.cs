using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Clients;

public sealed class Client
{
    private static readonly string[] AllowedAvatarColors =
        ["violet", "amber", "emerald", "sky", "rose", "slate"];

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = "";
    public string Industry { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string? Phone { get; private set; }
    public string? Website { get; private set; }
    public string Notes { get; private set; } = "";
    public string AvatarColor { get; private set; } = "";
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private Client() { }

    public static Client Create(
        Guid userId,
        string name,
        string industry,
        string email,
        string? phone,
        string? website,
        string? notes,
        string avatarColor,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ValidateUserId(userId);
        var trimmedName = ValidateName(name);
        var trimmedIndustry = ValidateIndustry(industry);
        ValidateEmail(email);
        ValidateWebsite(website);
        ValidateAvatarColor(avatarColor);

        return new Client
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = trimmedName,
            Industry = trimmedIndustry,
            Email = email.Trim(),
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            Website = string.IsNullOrWhiteSpace(website) ? null : website.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? "" : notes.Trim(),
            AvatarColor = avatarColor,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false
        };
    }

    public void Rename(string newName, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        Name = ValidateName(newName);
        Timestamps = Timestamps.Touch(clock);
    }

    public void UpdateContact(string? newEmail, string? newPhone, string? newWebsite, string? newNotes, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (newEmail is not null)
        {
            ValidateEmail(newEmail);
            Email = newEmail.Trim();
        }
        Phone = newPhone is null ? Phone : (string.IsNullOrWhiteSpace(newPhone) ? null : newPhone.Trim());
        if (newWebsite is not null)
        {
            ValidateWebsite(newWebsite);
            Website = string.IsNullOrWhiteSpace(newWebsite) ? null : newWebsite.Trim();
        }
        if (newNotes is not null)
            Notes = string.IsNullOrWhiteSpace(newNotes) ? "" : newNotes.Trim();
        Timestamps = Timestamps.Touch(clock);
    }

    public void SoftDelete(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (IsDeleted) return;
        IsDeleted = true;
        Timestamps = Timestamps.Touch(clock);
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("UserId must not be empty.");
    }

    private static string ValidateName(string name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > 120)
            throw new DomainException("Client name must be between 1 and 120 characters.");
        return trimmed;
    }

    private static string ValidateIndustry(string industry)
    {
        var trimmed = industry?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > 60)
            throw new DomainException("Industry must be between 1 and 60 characters.");
        return trimmed;
    }

    private static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email must not be empty.");
        if (email.Length > 254)
            throw new DomainException("Email must not exceed 254 characters.");
    }

    private static void ValidateWebsite(string? website)
    {
        if (!string.IsNullOrWhiteSpace(website) &&
            !Uri.TryCreate(website.Trim(), UriKind.Absolute, out _))
        {
            throw new DomainException($"Website '{website}' is not a valid absolute URL.");
        }
    }

    private static void ValidateAvatarColor(string avatarColor)
    {
        if (!AllowedAvatarColors.Contains(avatarColor, StringComparer.Ordinal))
            throw new DomainException($"AvatarColor '{avatarColor}' is not in the allowed palette.");
    }
}
