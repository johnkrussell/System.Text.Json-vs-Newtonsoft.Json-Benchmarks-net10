using System.Text.Json.Serialization;

namespace JsonBenchmarking.Models
{
    public sealed class Person
    {
        [JsonRequired] public string Name { get; set; } = "";
        public int Age { get; set; }
        public Address? Address { get; set; }
    }

    public sealed class Address
    {
        public string Line1 { get; set; } = "";
        public string City { get; set; } = "";
        public string Country { get; set; } = "";
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization)]
    [JsonDerivedType(typeof(Dog), typeDiscriminator: "dog")]
    [JsonDerivedType(typeof(Cat), typeDiscriminator: "cat")]
    public abstract class Animal
    {
        [JsonRequired] public string Name { get; set; } = "";
    }

    public sealed class Dog : Animal
    {
        public string Breed { get; set; } = "";
    }

    public sealed class Cat : Animal
    {
        public int Lives { get; set; } = 9;
    }

    // Node for reference-preserving demo
    public sealed class Node
    {
        public Node? Next { get; set; }
    }

    public record Record(int Value);

    public sealed class PersonStrict
    {
        [JsonPropertyName("name")] [JsonRequired] public string Name { get; set; } = "";
        [JsonPropertyName("age")] public int Age { get; set; }
    }


    public sealed class Product
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
    }

    
}
