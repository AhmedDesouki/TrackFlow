using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Clients;
using TrackFlow.Domain.Common;

namespace TrackFlow.Domain.Tests.Clients;

public sealed class ClientTests
{
    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FakeClock(Now);
    private static readonly FakeClock LaterClock = new FakeClock(Now.AddHours(1));

    private static Client MakeClient(
        string name = "Acme Corp",
        string industry = "Software",
        string email = "contact@acme.com",
        string? phone = null,
        string? website = null,
        string? notes = null,
        string avatarColor = "violet") =>
        Client.Create(Guid.NewGuid(), name, industry, email, phone, website, notes, avatarColor, Clock);

    [Fact]
    public void Create_HappyPath_SetsAllProperties()
    {
        var userId = Guid.NewGuid();
        var client = Client.Create(userId, "Acme Corp", "Software", "hello@acme.com", "+1-555-0100",
            "https://acme.com", "Top client", "amber", Clock);

        client.Id.Should().NotBeEmpty();
        client.UserId.Should().Be(userId);
        client.Name.Should().Be("Acme Corp");
        client.Industry.Should().Be("Software");
        client.Email.Should().Be("hello@acme.com");
        client.Phone.Should().Be("+1-555-0100");
        client.Website.Should().Be("https://acme.com");
        client.Notes.Should().Be("Top client");
        client.AvatarColor.Should().Be("amber");
        client.IsDeleted.Should().BeFalse();
        client.Timestamps.CreatedAt.Should().Be(Now);
    }

    [Fact]
    public void Create_ThrowsOnEmptyName() =>
        FluentActions.Invoking(() => MakeClient(name: ""))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsOnNameOver120Chars() =>
        FluentActions.Invoking(() => MakeClient(name: new string('X', 121)))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsOnEmptyIndustry() =>
        FluentActions.Invoking(() => MakeClient(industry: ""))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsOnIndustryOver60Chars() =>
        FluentActions.Invoking(() => MakeClient(industry: new string('X', 61)))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsOnEmptyEmail() =>
        FluentActions.Invoking(() => MakeClient(email: ""))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsOnEmailOver254Chars() =>
        FluentActions.Invoking(() => MakeClient(email: new string('a', 246) + "@acme.com"))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsOnMalformedWebsite() =>
        FluentActions.Invoking(() => MakeClient(website: "not-a-url"))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_AcceptsValidAbsoluteWebsite() =>
        FluentActions.Invoking(() => MakeClient(website: "https://example.com"))
            .Should().NotThrow();

    [Fact]
    public void Create_ThrowsOnOffPaletteAvatarColor() =>
        FluentActions.Invoking(() => MakeClient(avatarColor: "purple"))
            .Should().Throw<DomainException>();

    [Theory]
    [InlineData("violet"), InlineData("amber"), InlineData("emerald"),
     InlineData("sky"), InlineData("rose"), InlineData("slate")]
    public void Create_AcceptsAllPaletteColors(string color) =>
        FluentActions.Invoking(() => MakeClient(avatarColor: color))
            .Should().NotThrow();

    [Fact]
    public void Notes_DefaultsToEmpty_WhenNullInput()
    {
        var client = MakeClient(notes: null);
        client.Notes.Should().Be("");
    }

    [Fact]
    public void Notes_DefaultsToEmpty_WhenWhitespaceInput()
    {
        var client = MakeClient(notes: "   ");
        client.Notes.Should().Be("");
    }

    [Fact]
    public void Rename_UpdatesNameAndBumpsUpdatedAt()
    {
        var client = MakeClient();
        client.Rename("New Name", LaterClock);

        client.Name.Should().Be("New Name");
        client.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }

    [Fact]
    public void Rename_ThrowsOnEmptyName()
    {
        var client = MakeClient();
        FluentActions.Invoking(() => client.Rename("", LaterClock))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void Rename_ThrowsOnNameOver120Chars()
    {
        var client = MakeClient();
        FluentActions.Invoking(() => client.Rename(new string('X', 121), LaterClock))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void UpdateContact_NullEmail_LeavesEmailUnchanged()
    {
        var client = MakeClient(email: "original@acme.com");
        client.UpdateContact(null, "+1-555-9999", null, null, LaterClock);
        client.Email.Should().Be("original@acme.com");
    }

    [Fact]
    public void UpdateContact_NullPhone_LeavesPhoneUnchanged()
    {
        var client = MakeClient(phone: "+1-555-1234");
        client.UpdateContact(null, null, null, null, LaterClock);
        client.Phone.Should().Be("+1-555-1234");
    }

    [Fact]
    public void UpdateContact_NullWebsite_LeavesWebsiteUnchanged()
    {
        var client = MakeClient(website: "https://original.com");
        client.UpdateContact(null, null, null, null, LaterClock);
        client.Website.Should().Be("https://original.com");
    }

    [Fact]
    public void UpdateContact_NullNotes_LeavesNotesUnchanged()
    {
        var client = MakeClient(notes: "Keep this");
        client.UpdateContact(null, null, null, null, LaterClock);
        client.Notes.Should().Be("Keep this");
    }

    [Fact]
    public void UpdateContact_NonNullFields_AreUpdated()
    {
        var client = MakeClient(email: "old@acme.com", phone: "+1-555-0001",
            website: "https://old.com", notes: "Old notes");
        client.UpdateContact("new@acme.com", "+1-555-9999", "https://new.com", "New notes", LaterClock);

        client.Email.Should().Be("new@acme.com");
        client.Phone.Should().Be("+1-555-9999");
        client.Website.Should().Be("https://new.com");
        client.Notes.Should().Be("New notes");
        client.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }

    [Fact]
    public void SoftDelete_MarksDeleted()
    {
        var client = MakeClient();
        client.SoftDelete(LaterClock);
        client.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void SoftDelete_IsIdempotent()
    {
        var client = MakeClient();
        client.SoftDelete(LaterClock);
        var act = () => client.SoftDelete(LaterClock);
        act.Should().NotThrow();
        client.IsDeleted.Should().BeTrue();
    }
}
