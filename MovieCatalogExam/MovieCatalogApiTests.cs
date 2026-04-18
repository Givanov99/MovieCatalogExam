using System;
using System.Net;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
using MovieCatalogExam.Models;


namespace MovieCatalogExam
{
    [TestFixture]
    public class Tests
    {
        private RestClient client;
        private static string lastCreatedMovieId;

        private const string BaseUrl = "http://144.91.123.158:5000";
        private const string LoginEmail = "GI2026@softuni.com";
        private const string LoginPassword = "GI2026";

        [OneTimeSetUp]
        public void Setup()
        {
            string jwtToken = GetJwtToken(LoginEmail, LoginPassword);

            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };

            this.client = new RestClient(options);
        }

        private string GetJwtToken(string email, string password)
        {
            var tempClient = new RestClient(BaseUrl);
            var request = new RestRequest("/api/User/Authentication", Method.Post);

            request.AddJsonBody(new
            {
                email,
                password
            });

            var response = tempClient.Execute(request);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
                var token = content.GetProperty("accessToken").GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token not found.");
                }

                return token;
            }

            throw new InvalidOperationException($"Auth failed: {response.StatusCode}");
        }

        [Order(1)]
        [Test]

        public void CreateMovie_WithRequiredFields_ShouldReturnSuccess()
        {
            var movieData = new MovieDTO
            {
                Title = "Test Movie",
                Description = "This is a test movie description."
            };

            var request = new RestRequest("/api/Movie/Create", Method.Post);
            request.AddJsonBody(movieData);

            var response = this.client.Execute(request);

            var createResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK.");

            Assert.That(createResponse.Msg, Is.EqualTo("Movie created successfully!"));
            Assert.That(createResponse.Movie, Is.Not.Null);
            Assert.That(createResponse.Movie.Id, Is.Not.Null.And.Not.Empty);

            lastCreatedMovieId = createResponse.Movie.Id;
        }

        [Order(2)]
        [Test]

        public void EditMovie_ShouldReturnSuccess()
        {
            var request = new RestRequest($"/api/Movie/Edit?movieId={lastCreatedMovieId}", Method.Put);

            request.AddJsonBody(new
            {
                title = "Edited Movie",
                description = "Edited Description"
            });

            var response = client.Execute(request);

            var data = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(data.Msg, Is.EqualTo("Movie edited successfully!"));
        }

        [Order(3)]
        [Test]

        public void GetAllMovies_ShouldReturnNonEmpty()
        {
            var request = new RestRequest("/api/Catalog/All", Method.Get);

            var response = client.Execute(request);

            var data = JsonSerializer.Deserialize<List<MovieDTO>>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(data, Is.Not.Empty);
        }

        [Order(4)]
        [Test]

        public void DeleteMovie_ShouldReturnSuccess()
        {
            var request = new RestRequest($"/api/Movie/Delete?movieId={lastCreatedMovieId}", Method.Delete);

            var response = client.Execute(request);

            var data = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(data.Msg, Is.EqualTo("Movie deleted successfully!"));
        }

        [Order(5)]
        [Test]
        public void CreateMovie_WithMissingRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Movie/Create", Method.Post);

            request.AddJsonBody(new { });

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Order(6)]
        [Test]
        public void EditNonExistingMovie_ShouldReturnBadRequest()
        {
            string fakeId = "invalid-id";

            var request = new RestRequest($"/api/Movie/Edit?movieId={fakeId}", Method.Put);

            request.AddJsonBody(new
            {
                title = "Edited Movie",
                description = "Edited Description"
            });

            var response = this.client.Execute(request);

            var data = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(data.Msg, Does.Contain("Unable to edit the movie"));
        }

        [Order(7)]
        [Test]
        public void DeleteNonExistingMovie_ShouldReturnBadRequest()
        {
            string fakeId = "invalid-id";

            var request = new RestRequest($"/api/Movie/Delete?movieId={fakeId}", Method.Delete);

            var response = this.client.Execute(request);

            var data = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(data.Msg, Does.Contain("Unable to delete the movie"));
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            this.client?.Dispose();
        }
    }
}