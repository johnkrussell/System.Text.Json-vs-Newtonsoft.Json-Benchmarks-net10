using System.Text.Json.Nodes;
using BenchmarkDotNet.Running;
using JsonBenchmarking;
using JsonBenchmarking.Benches;
using JsonBenchmarking.Data;
using JsonBenchmarking.Models;
using Newtonsoft.Json.Linq;
using NJ = Newtonsoft.Json;
using STJ = System.Text.Json;

static void Title(string s) { Console.WriteLine(); Console.ForegroundColor = ConsoleColor.White; Console.BackgroundColor = ConsoleColor.DarkBlue; Console.Write($" {s} "); Console.ResetColor(); Console.WriteLine(); }
static void Warn(string s) { Console.ForegroundColor = ConsoleColor.Magenta; Console.WriteLine(s); Console.ResetColor(); }

Console.OutputEncoding = System.Text.Encoding.UTF8;

while (true)
{
    Console.Clear();
    Title("System.Text.Json vs Newtonsoft.Json – .NET 10 RC1 demo (jkrussell.dev)");
    Console.WriteLine("1) Feature tour (8 quick examples)");
    Console.WriteLine("2) Benchmark: POCO vs string/stream");
    Console.WriteLine("3) Benchmark: 5MB dataset (string vs stream)");
    Console.WriteLine("X) Exit");
    Console.Write("> ");
    var key = Console.ReadKey(intercept: true).Key;
    Console.WriteLine();
    switch (key)
    {
        case ConsoleKey.D1:
        case ConsoleKey.NumPad1:
            await FeatureTourAsync();
            Pause(); break;

        case ConsoleKey.D2:
        case ConsoleKey.NumPad2:
            BenchmarkRunner.Run<JsonBenches>(); Pause(); break;

        case ConsoleKey.D3:
        case ConsoleKey.NumPad3:
            BenchmarkRunner.Run<FileDatasetBenches>(); Pause(); break;

        case ConsoleKey.X: return;
        default: break;
    }
}

static void Pause()
{
    Console.WriteLine("\nPress any key to return to menu...");
    Console.ReadKey(true);
}

static async Task FeatureTourAsync()
{
    // 1. Strict mode (.NET 10 RC1)
    Title("1. Strict mode: duplicate keys and numbers-as-strings (.NET 10 RC1)");

    var dup = """{"sameKey":1,"sameKey":2}""";

    // System.Text.Json strict duplicate detection
    try { _ = STJ.JsonSerializer.Deserialize<Dictionary<string,int>>(dup, STJ.JsonSerializerOptions.Strict); }
    catch (STJ.JsonException ex) { Warn($"Strict System.Text.Json duplicate keys: {ex.GetType().Name} - {ex.Message}"); }

    // System.Text.Json strict number-as-string detection
    try { _ = STJ.JsonSerializer.Deserialize<Dictionary<string, int>>("""{"n":"1"}""", STJ.JsonSerializerOptions.Strict); }
    catch (STJ.JsonException ex) { Warn($"Strict System.Text.Json number as string: {ex.Message}"); }

    // System.Text.Json default last-wins behaviour
    var stjDict = STJ.JsonSerializer.Deserialize<Dictionary<string,int>>(dup)!;
    Console.WriteLine($"System.Text.Json default 'sameKey' = {stjDict["sameKey"]} (last wins)");

    // Newtonsoft.Json: strict duplicate detection
    var loadSettings = new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };
    try { _ = JObject.Parse(dup, loadSettings); }
    catch (NJ.JsonReaderException ex) { Warn($"Newtonsoft.Json threw: {ex.GetType().Name} - {ex.Message}"); }

    // 2. PipeReader (.NET 10 RC1)
    Title("2. PipeReader with System.Text.Json (.NET 10 RC1)");
    var pipeArray = await DataUtils.DeserializeFromFile_SystemTextJson_PipeReaderAsync<List<object>>();
    Console.WriteLine($"Parsed array length (PipeReader): {pipeArray?.Count}");

    // 3. Source generation round-trip
    Title("3. Source generation: serialize/deserialize via AppJsonContext");
    var products = new List<Product> { new() { Id = 1, Name = "Widget" }, new() { Id = 2, Name = "Thing" } };
    var jsonGen = STJ.JsonSerializer.Serialize(products, AppJsonContext.Default.ListProduct);
    var roundtrip = STJ.JsonSerializer.Deserialize(jsonGen, AppJsonContext.Default.ListProduct)!;
    Console.WriteLine($"Round-tripped {roundtrip.Count} products (source-gen).");

    // 4. Reference preservation (STJ default vs Preserve) + Newtonsoft contrast
    Title("4. Reference preservation");

    // 2-node cycle: root -> child -> root
    var root = new Node();
    root.Next = new Node { Next = root };

    // System.Text.Json default: throws on cycles
    try
    {
        _ = STJ.JsonSerializer.Serialize(root);
    }
    catch (STJ.JsonException ex)
    {
        Warn($"System.Text.Json default threw (cycle detected): {ex.Message}");
    }

    // System.Text.Json with Preserve: round-trips identity using $id/$ref
    var stjOpts = new STJ.JsonSerializerOptions
    {
        ReferenceHandler = STJ.Serialization.ReferenceHandler.Preserve
    };
    var stjJson = STJ.JsonSerializer.Serialize(root, stjOpts);
    var stjBack = STJ.JsonSerializer.Deserialize<Node>(stjJson, stjOpts)!;
    Console.WriteLine($"System.Text.Json preserved identity: {ReferenceEquals(stjBack, stjBack.Next!.Next)}; len={stjJson.Length}");

    // Newtonsoft.Json equivalent: PreserveReferencesHandling + Serialize
    var njSettings = new NJ.JsonSerializerSettings
    {
        PreserveReferencesHandling = NJ.PreserveReferencesHandling.All,
        ReferenceLoopHandling = NJ.ReferenceLoopHandling.Serialize
    };

    try
    {
        _ = NJ.JsonConvert.SerializeObject(root); // default: throws on self-referencing loops
    }
    catch (NJ.JsonSerializationException ex)
    {
        Warn($"Newtonsoft.Json default threw (cycle detected): {ex.Message}");
    }

    var njJson = NJ.JsonConvert.SerializeObject(root, njSettings);
    var njBack = NJ.JsonConvert.DeserializeObject<Node>(njJson, njSettings)!;
    Console.WriteLine($"Newtonsoft.Json preserved identity:  {ReferenceEquals(njBack, njBack.Next!.Next)}; len={njJson.Length}");

    // 5. Polymorphism + [JsonRequired]
    Title("5. Polymorphism + [JsonRequired]");
    Animal[] pets = { new Cat { Name = "Mittens", Lives = 9 }, new Dog { Name = "Rex", Breed = "Collie" } };
    var petsJson = STJ.JsonSerializer.Serialize(pets);
    Console.WriteLine("Valid polymorphic payload: " + petsJson);

    var roundTripped = STJ.JsonSerializer.Deserialize<Animal[]>(petsJson)!;
    Console.WriteLine($"Deserialized (round-trip) {roundTripped.Length} animals: [{string.Join(", ", roundTripped.Select(a => a.GetType().Name))}]");

    try
    {
        var bad = """[{ "$type": "dog", "breed": "Husky" }]""";
        _ = STJ.JsonSerializer.Deserialize<Animal[]>(bad);
    }
    catch (STJ.JsonException ex) { Warn($"'Name' missing, exception thrown: {ex.GetType().Name} - {ex.Message}"); }

    // 6. Naming policy: snake_case
    Title("6. Naming policy: snake_case");
    var anon = new { FirstName = "Cecil", OrderCount = 3 };
    Console.WriteLine("Without snake: " + STJ.JsonSerializer.Serialize(anon));
    Console.WriteLine("With snake: " + STJ.JsonSerializer.Serialize(anon, new STJ.JsonSerializerOptions { PropertyNamingPolicy = STJ.JsonNamingPolicy.SnakeCaseLower }));

    // 7. DateOnly / TimeOnly
    Title("7. DateOnly / TimeOnly interop");
    var o = new { D = DateOnly.FromDateTime(DateTime.UtcNow), T = TimeOnly.FromDateTime(DateTime.UtcNow) };
    Console.WriteLine(STJ.JsonSerializer.Serialize(o));

    // 8. DOM/query: JsonNode vs JSONPath (read + modify)
    Title("8. DOM/query: JsonNode vs JSONPath");
    var doc = """{"items":[{"name":"alpha"},{"name":"beta"}]}""";

    var node = JsonNode.Parse(doc)!;
    Console.WriteLine("System.Text.Json first: " + node["items"]![0]!["name"]!.GetValue<string>());
    node["items"]![0]!["name"] = "ALPHA";
    Console.WriteLine("System.Text.Json modified: " + node["items"]![0]!["name"]!.GetValue<string>());

    var jobj = JObject.Parse(doc);
    Console.WriteLine("Newtonsoft.Json first: " + jobj.SelectToken("$.items[0].name")!.Value<string>());
    jobj.SelectToken("$.items[0].name")!.Replace("ALPHA");
    Console.WriteLine("Newtonsoft.Json modified: " + jobj.SelectToken("$.items[0].name")!.Value<string>());

}
