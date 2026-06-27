using AffinityIT.Services.Schedules.Core.Entities;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace AffinityIT.Services.Schedules.Infrastructure.Persistence.Settings;

public static class MongoSerialization
{
    private static bool _registered;

    public static void SetupMongo()
    {
        if (_registered)
        {
            return;
        }

        RegisterSerializers();
        RegisterClassMaps();
        _registered = true;
    }

    private static void RegisterSerializers()
    {
        // This is not obsolete, the mongols lie :reee:
        BsonDefaults.GuidRepresentation = GuidRepresentation.Standard;

        BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

        BsonSerializer.RegisterSerializer(new NullableJsonElementBsonSerializer());
    }

    private static void RegisterClassMaps()
    {
        BsonClassMap.RegisterClassMap<Job>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
        });

        BsonClassMap.RegisterClassMap<Log>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
        });
    }
}
