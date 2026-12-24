using System.Text.Json;
using System.Text.Json.Serialization;

namespace Plugin.FirebasePushNotifications.Internals
{
    /// <summary>
    /// Reads values declared as <see cref="object"/> as CLR primitives (<see cref="string"/>, <see cref="bool"/>,
    /// <see cref="long"/>, <see cref="double"/>) instead of <see cref="JsonElement"/>.
    /// </summary>
    /// <remarks>
    /// Notification data is exposed as <c>IDictionary&lt;string, object&gt;</c>.
    /// Consumers expect primitive values, no matter if the notification was queued on disk or not.
    /// JSON objects and arrays are returned as <see cref="JsonElement"/>.
    /// </remarks>
    internal sealed class ObjectJsonConverter : JsonConverter<object>
    {
        public override object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    return reader.GetString();
                case JsonTokenType.True:
                    return true;
                case JsonTokenType.False:
                    return false;
                case JsonTokenType.Number:
                    if (reader.TryGetInt64(out var longValue))
                    {
                        return longValue;
                    }

                    return reader.GetDouble();
                default:
                    return JsonElement.ParseValue(ref reader);
            }
        }

        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            var runtimeType = value.GetType();
            if (runtimeType == typeof(object))
            {
                writer.WriteStartObject();
                writer.WriteEndObject();
                return;
            }

            JsonSerializer.Serialize(writer, value, runtimeType, options);
        }
    }
}
