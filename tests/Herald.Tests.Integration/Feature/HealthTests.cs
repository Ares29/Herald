using FluentAssertions;
using Herald.Tests.Integration.Fixture;
using Xunit;

namespace Herald.Tests.Integration.Feature;

public class HealthTests : TestFixture
{
    [Fact]
    public async Task Live_Returns204_EvenWhenEntraIsDown()
    {
        Fake.EntraIsDown = true;

        (await Herald.GetHealthLiveAsync()).Status.Should().Be(204);
    }

    [Fact]
    public async Task Ready_Returns204_WithoutContactingZeptoMail()
    {
        (await Herald.GetHealthReadyAsync()).Status.Should().Be(204);
        Fake.Emails.Should().BeEmpty();
    }

    [Fact]
    public async Task Ready_WhenSigningKeysCannotBeLoaded_Returns503()
    {
        Fake.EntraIsDown = true;

        (await Herald.GetHealthReadyAsync()).Status.Should().Be(503);
    }
}
