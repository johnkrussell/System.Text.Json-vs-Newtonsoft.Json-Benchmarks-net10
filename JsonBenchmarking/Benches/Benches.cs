using BenchmarkDotNet.Attributes;
using STJ = System.Text.Json;
using NJ = Newtonsoft.Json;
using JsonBenchmarking.Models;
using JsonBenchmarking.Data;

namespace JsonBenchmarking.Benches
{
    [MemoryDiagnoser]
    public class JsonBenches
    {
        private readonly Person _person = new()
        {
            Name = "Ben Mark",
            Age = 32,
            Address = new Address { Line1 = "123 High Street", City = "London", Country = "UK" }
        };

        private readonly string _rawJson;

        public JsonBenches()
        {
            _rawJson = STJ.JsonSerializer.Serialize(new List<object> {
                new { id = 1, name = "John" }, new { id = 2, name = "Ben" }, new { id=3, name="Mark" }
            });
        }

        [Benchmark(Description = "System.Text.Json: Serialize POCO")]
        public string STJ_Serialize_POCO() => STJ.JsonSerializer.Serialize(_person);

        [Benchmark(Description = "Newtonsoft.Json: Serialize POCO")]
        public string NJ_Serialize_POCO() => NJ.JsonConvert.SerializeObject(_person);

        [Benchmark(Description = "System.Text.Json: Deserialize POCO")]
        public Person? STJ_Deserialize_POCO() => STJ.JsonSerializer.Deserialize<Person>(STJ.JsonSerializer.Serialize(_person));

        [Benchmark(Description = "Newtonsoft.Json: Deserialize POCO")]
        public Person? NJ_Deserialize_POCO() => NJ.JsonConvert.DeserializeObject<Person>(NJ.JsonConvert.SerializeObject(_person));
    }

    [MemoryDiagnoser]
    public class FileDatasetBenches
    {
        [Benchmark(Description = "System.Text.Json: From string")]
        public List<object>? STJ_FromString()
        {
            var raw = File.ReadAllText(DataUtils.DataFilePath);
            return STJ.JsonSerializer.Deserialize<List<object>>(raw);
        }

        [Benchmark(Description = "Newtonsoft.Json: From string")]
        public List<object>? NJ_FromString()
        {
            var raw = File.ReadAllText(DataUtils.DataFilePath);
            return NJ.JsonConvert.DeserializeObject<List<object>>(raw);
        }

        [Benchmark(Description = "System.Text.Json: Stream -> DeserializeAsync<List<object>>")]
        public async Task<List<object>?> STJ_Stream_Async()
        {
            using var fs = File.OpenRead(DataUtils.DataFilePath);
            return await STJ.JsonSerializer.DeserializeAsync<List<object>>(fs);
        }

        [Benchmark(Description = "System.Text.Json: PipeReader -> DeserializeAsync<List<object>> (.NET 10)")]
        public async Task<List<object>?> STJ_PipeReader_Async()
            => await DataUtils.DeserializeFromFile_SystemTextJson_PipeReaderAsync<List<object>>();

        [Benchmark(Description = "Newtonsoft.Json: Stream -> Deserialize<List<object>>")]
        public List<object>? NJ_Stream()
            => DataUtils.DeserializeFromFile_Newtonsoft_Stream<List<object>>();
    }
}
