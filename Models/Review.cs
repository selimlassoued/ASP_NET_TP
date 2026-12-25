using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AspCoreFirstApp.Models;


[BsonIgnoreExtraElements]
public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }          

    public string Author { get; set; } = string.Empty;

    public int Rating { get; set; }          

    [BsonIgnoreIfNull]
    public string? Comment { get; set; }

    [BsonIgnoreIfNull]
    public List<string>? Tags { get; set; }

    [BsonIgnoreIfNull]
    public bool? Spoiler { get; set; }      

    [BsonIgnoreIfNull]
    public string? Language { get; set; }     

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
