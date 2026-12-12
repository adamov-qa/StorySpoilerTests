using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using StorySpoilerTests.DTOs;

namespace StorySpoilerTests;

[TestFixture]
public class StoryTests
{
    private RestClient client = null!;
    private static string storyId = string.Empty;

    [OneTimeSetUp]
    public void Setup()
    {
        string baseUrl = "http://144.91.123.158:100/api/";

        using var authClient = new RestClient(baseUrl);

        var request = new RestRequest(
            "User/Authentication", Method.Post);

        request.AddJsonBody(new
        {
            userName = Environment.GetEnvironmentVariable("STORY_USERNAME"),
            password = Environment.GetEnvironmentVariable("STORY_PASSWORD")
        });

        var response = authClient.Execute(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var json = JsonDocument.Parse(response.Content!);

        string token = json.RootElement
            .GetProperty("accessToken").GetString()!;

        Assert.That(token, Is.Not.Null.And.Not.Empty);

        client = new RestClient(new RestClientOptions(baseUrl)
        {
            Authenticator = new JwtAuthenticator(token)
        });
    }

   [Test, Order(1)]
public void CreateStoryTest()
{
    var story = new StoryDTO
    {
        Title = "TestStory" + Guid.NewGuid().ToString("N")[..8],
        Description = "Created by automated API test.",
        Url = ""
    };

    var request = new RestRequest("Story/Create", Method.Post);
    request.AddJsonBody(story);

    var response = client.Execute<ApiResponseDTO>(request);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    Assert.That(response.Data, Is.Not.Null);
    Assert.That(response.Data!.StoryId, Is.Not.Null.And.Not.Empty);
    Assert.That(response.Data.Msg, Is.EqualTo("Successfully created!"));

    storyId = response.Data.StoryId!;
}

[Test, Order(2)]
public void EditStoryTest()
{
    var story = new StoryDTO
    {
        Title = "EditedStory" + Guid.NewGuid().ToString("N")[..8],
        Description = "Updated by automated API test.",
        Url = ""
    };

    var request = new RestRequest(
        $"Story/Edit/{storyId}", Method.Put);

    request.AddJsonBody(story);

    var response = client.Execute<ApiResponseDTO>(request);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Data, Is.Not.Null);
    Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
}

[Test, Order(3)]
public void GetAllStoriesTest()
{
    var request = new RestRequest("Story/All", Method.Get);

    var response = client.Execute<List<StoryDTO>>(request);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Data, Is.Not.Null.And.Not.Empty);
}

[Test, Order(4)]
public void DeleteStoryTest()
{
    var request = new RestRequest(
        $"Story/Delete/{storyId}", Method.Delete);

    var response = client.Execute<ApiResponseDTO>(request);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Data, Is.Not.Null);
    Assert.That(response.Data!.Msg, Is.EqualTo("Deleted successfully!"));
}

[Test, Order(5)]
public void CreateStoryWithoutRequiredFieldsTest()
{
    var story = new StoryDTO
    {
        Title = "",
        Description = "",
        Url = ""
    };

    var request = new RestRequest("Story/Create", Method.Post);
    request.AddJsonBody(story);

    var response = client.Execute(request);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
}

[Test, Order(6)]
public void EditNonExistingStoryTest()
{
    var story = new StoryDTO
    {
        Title = "NonExistingStory",
        Description = "Attempt to edit a missing story.",
        Url = ""
    };

    var request = new RestRequest(
        $"Story/Edit/{Guid.NewGuid()}", Method.Put);

    request.AddJsonBody(story);

    var response = client.Execute<ApiResponseDTO>(request);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    Assert.That(response.Data, Is.Not.Null);
    Assert.That(response.Data!.Msg, Is.EqualTo("No spoilers..."));
}

[Test, Order(7)]
public void DeleteNonExistingStoryTest()
{
    var request = new RestRequest(
        $"Story/Delete/{Guid.NewGuid()}", Method.Delete);

    var response = client.Execute<ApiResponseDTO>(request);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.Data, Is.Not.Null);
    Assert.That(response.Data!.Msg,
        Is.EqualTo("Unable to delete this story spoiler!"));
}
    [OneTimeTearDown]
    public void Cleanup()
    {
        client?.Dispose();
    }
}