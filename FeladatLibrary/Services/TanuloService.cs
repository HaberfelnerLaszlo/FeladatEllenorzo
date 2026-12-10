
using FeladatLibrary.Data;
using FeladatLibrary.Models;

using Newtonsoft.Json;

using System.Text;
namespace FeladatLibrary.Services
{
    public class TanuloService(GlobalData data) : ITanuloService
    {
        //#if ANDROID
        //        		private string _baseUrl = "http://10.0.2.2:7130";
        //#else
        //        private string _baseUrl = "http://localhost:7130";
        //#endif
        //        private string _baseUrl = "https://fapi.haberfelner.eu";
        private string _baseUrl = data.ApiUrl;

        public string msg = "";

        public async Task<MainResponse> CreateTanulo(Tanulo tanulo)
        {
            var returnResponse = new MainResponse();
            try
            {
                using (var client = new HttpClient())
                {
                    string url = $"{_baseUrl}/tanulo";
                    tanulo.Csoportok = [];

                    var serializeContent = JsonConvert.SerializeObject(tanulo);

                    var apiResponse = await client.PostAsync(url, new StringContent(serializeContent, Encoding.UTF8, "application/json"));

                    if (apiResponse.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var response = await apiResponse.Content.ReadAsStringAsync();
                        returnResponse = JsonConvert.DeserializeObject<MainResponse>(response);
                if (returnResponse is null) throw new NullReferenceException();
                    }
                }
            }
            catch (Exception ex)
            {
                if (returnResponse is null) throw new NullReferenceException();
                returnResponse.IsSuccess = false;
                returnResponse.ErrorMessage = ex.Message.Contains("409") ? "Már létezik ilyen tanuló a rendszerben!" : ex.Message;
            }
            return returnResponse;
        }
        public async Task<Tanulo> GetTanulo(Guid id)
        {
            var returnResponse = new Tanulo();
            try
            {
                using (var client = new HttpClient())
                {
                    string url = $"{_baseUrl}/tanulo/{id}";
                    var apiResponse = await client.GetAsync(url);

                    if (apiResponse.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var response = await apiResponse.Content.ReadAsStringAsync();
                        var deserilizeResponse = JsonConvert.DeserializeObject<MainResponse>(response);
                        if (deserilizeResponse is null) throw new NullReferenceException();
                        if (deserilizeResponse.IsSuccess)
                        {
                            returnResponse = JsonConvert.DeserializeObject<Tanulo>(deserilizeResponse.Content?.ToString() ?? string.Empty);
                            if (returnResponse is null) throw new NullReferenceException();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                msg = ex.Message;
                return new Tanulo();
            }
            return returnResponse;
        }

        public async Task<List<Tanulo>> GetTanulok()
        {
            var returnResponse = new List<Tanulo>();
            try
            {
                using (var client = new HttpClient())
                {
                    string url = $"{_baseUrl}/tanulo";
                    var apiResponse = await client.GetAsync(url);

                    if (apiResponse.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var response = await apiResponse.Content.ReadAsStringAsync();
                        var deserilizeResponse = JsonConvert.DeserializeObject<MainResponse>(response);
                        if (deserilizeResponse is null) throw new NullReferenceException();
                        if (deserilizeResponse.IsSuccess)
                        {
                            returnResponse = JsonConvert.DeserializeObject<List<Tanulo>>(deserilizeResponse.Content?.ToString() ?? string.Empty);
                            if (returnResponse is null) throw new NullReferenceException();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                msg = ex.Message;
                return new List<Tanulo>();
            }
            return returnResponse;
        }

        public async Task<List<TanuloSync>> GetTanulokToIds()
        {
            var returnResponse = new List<TanuloSync>();
            try
            {
                using (var client = new HttpClient())
                {
                    string url = $"{_baseUrl}/tanulokids";
                    var apiResponse = await client.GetAsync(url);

                    if (apiResponse.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var response = await apiResponse.Content.ReadAsStringAsync();
                        var deserilizeResponse = JsonConvert.DeserializeObject<MainResponse>(response);
                        if (deserilizeResponse is null) throw new NullReferenceException();
                        if (deserilizeResponse.IsSuccess)
                        {
                            returnResponse = JsonConvert.DeserializeObject<List<TanuloSync>>(deserilizeResponse.Content?.ToString() ?? string.Empty);
                        }
                    }
                }
                if (returnResponse is null) throw new NullReferenceException();
            }
            catch (Exception ex)
            {
                msg = ex.Message;
            }
            return returnResponse ?? [];

        }

        public async Task<List<TanuloSync>> GetTanulokToIds(string osztaly)
        {
            var returnResponse = new List<TanuloSync>();
            try
            {
                using (var client = new HttpClient())
                {
                    string url = $"{_baseUrl}/tanulokids/{osztaly}";
                    var apiResponse = await client.GetAsync(url);

                    if (apiResponse.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var response = await apiResponse.Content.ReadAsStringAsync();
                        var deserilizeResponse = JsonConvert.DeserializeObject<MainResponse>(response);
                        if (deserilizeResponse is null) throw new NullReferenceException();
                        if (deserilizeResponse.IsSuccess)
                        {
                            returnResponse = JsonConvert.DeserializeObject<List<TanuloSync>>(deserilizeResponse.Content?.ToString() ?? string.Empty);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                msg = ex.Message;
            }
            return returnResponse ?? [];

        }

        public async Task<MainResponse> Athelyez(Guid tanuloId, Guid csoportId)
        {
            return await KuldesAsync(HttpMethod.Put, $"{_baseUrl}/tanulo/{tanuloId}/athelyez/{csoportId}");
        }

        public async Task<MainResponse> TanevZaras()
        {
            return await KuldesAsync(HttpMethod.Post, $"{_baseUrl}/tanevzaras", TimeSpan.FromMinutes(5));
        }

        /// <summary>Törzs nélküli kérés, amelyre az API MainResponse-t ad vissza.</summary>
        private static async Task<MainResponse> KuldesAsync(HttpMethod method, string url, TimeSpan? timeout = null)
        {
            var returnResponse = new MainResponse();
            try
            {
                using var client = new HttpClient();
                if (timeout is not null) client.Timeout = timeout.Value;
                using var request = new HttpRequestMessage(method, url);
                var apiResponse = await client.SendAsync(request);
                var response = await apiResponse.Content.ReadAsStringAsync();
                if (apiResponse.IsSuccessStatusCode)
                {
                    returnResponse = JsonConvert.DeserializeObject<MainResponse>(response) ?? new MainResponse { IsSuccess = false, ErrorMessage = "Üres válasz érkezett." };
                }
                else
                {
                    returnResponse.IsSuccess = false;
                    returnResponse.ErrorMessage = $"Hiba ({(int)apiResponse.StatusCode}): {response}";
                }
            }
            catch (Exception ex)
            {
                returnResponse.IsSuccess = false;
                returnResponse.ErrorMessage = ex.Message;
            }
            return returnResponse;
        }

        public Task<MainResponse> UpdateTanulo(Guid id, Tanulo tanulo)
        {
            throw new NotImplementedException();
        }
        public Task<MainResponse> DeleteTanulo(Guid id)
        {
            throw new NotImplementedException();
        }

    }
}