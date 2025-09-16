using System.IO.Pipelines;
using STJ = System.Text.Json;
using NJ = Newtonsoft.Json;

namespace JsonBenchmarking.Data
{
    public static class DataUtils
    {
        public static string AppDataPath => Path.Combine(AppContext.BaseDirectory, "App_Data");
        public static string DataFilePath => Path.Combine(AppDataPath, "5MB.json");

        public static async Task<T?> DeserializeFromFile_SystemTextJson_PipeReaderAsync<T>()
        {
            await using var fs = File.OpenRead(DataFilePath);

            var reader = PipeReader.Create(fs, new StreamPipeReaderOptions(leaveOpen: true));

            try
            {
                return await STJ.JsonSerializer.DeserializeAsync<T>(reader);
            }
            finally
            {
                reader.Complete();
            }
        }

        public static T? DeserializeFromFile_Newtonsoft_Stream<T>()
        {
            using var fs = File.OpenRead(DataFilePath);
            using var sr = new StreamReader(fs);
            using var jr = new NJ.JsonTextReader(sr);
            var serializer = new NJ.JsonSerializer();
            return serializer.Deserialize<T>(jr);
        }
    }
}