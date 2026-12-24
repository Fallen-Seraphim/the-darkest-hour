using Content.Server._DarkestHour.Characters;
using Content.Shared._DarkestHour.Characters;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture]
public sealed class DHServicePreferencesTest
{
    [Test]
    public void IndependentSquadsSurviveSave()
    {
        var details = new DHCharacterDetails
        {
            RepublicSquad = "Alpha",
            EmpireSquad = "Tau",
            ExpeditionSquad = "Golf",
        };
        var saved = DHCharacterDetailsDb.Deserialize(DHCharacterDetailsDb.Serialize(details));
        Assert.That(saved.RepublicSquad, Is.EqualTo("Alpha"));
        Assert.That(saved.EmpireSquad, Is.EqualTo("Tau"));
        Assert.That(saved.ExpeditionSquad, Is.EqualTo("Golf"));
    }

    [Test]
    public void ExistingProfilesDefaultToAutomaticExpeditionAssignment()
    {
        var saved = DHCharacterDetailsDb.Deserialize("""{"EmpireSquad":"Tau","RepublicSquad":"Bravo"}""");
        Assert.That(saved.ExpeditionSquad, Is.Null);
        Assert.That(saved.EmpireSquad, Is.EqualTo("Tau"));
        Assert.That(saved.RepublicSquad, Is.EqualTo("Bravo"));
    }
}
