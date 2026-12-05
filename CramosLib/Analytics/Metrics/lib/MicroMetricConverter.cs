using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    /// <summary>
    /// Custom converter for MicroMetric to handle polymorphic serialization and internal buffer restoration.
    /// Optimized for massive snapshot files to prevent 'Unexpected end of content' errors.
    /// </summary>
    public class MicroMetricConverter : JsonConverter
    {
        private static Dictionary<MicroMetric.ID, Type> _typeMap;
        private static bool _initialized = false;
        private static readonly object _lock = new object();

        private static void InitializeMap()
        {
            if (_initialized) return;
            lock (_lock)
            {
                if (_initialized) return;
                _typeMap = new Dictionary<MicroMetric.ID, Type>();

                // Auto-discover all non-abstract subclasses of MicroMetric in the assembly
                var types = Assembly.GetAssembly(typeof(MicroMetric)).GetTypes()
                    .Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(MicroMetric)));

                foreach (var type in types)
                {
                    try
                    {
                        var instance = (MicroMetric)Activator.CreateInstance(type, true);
                        if (!_typeMap.ContainsKey(instance.id))
                        {
                            _typeMap.Add(instance.id, type);
                        }
                    }
                    catch { /* Skip types without accessible parameterless constructors */ }
                }
                _initialized = true;
            }
        }

        public override bool CanConvert(Type objectType) => typeof(MicroMetric).IsAssignableFrom(objectType);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;

            InitializeMap();

            // Load the current JSON tree into a JObject. 
            // In large files, if the stream is truncated, JObject.Load will catch it here.
            JObject jo;
            try
            {
                jo = JObject.Load(reader);
            }
            catch (Exception ex)
            {
                throw new JsonSerializationException("Critical failure loading JObject subtree. Stream might be truncated or corrupted at this position.", ex);
            }

            JToken idToken = jo["id"];
            if (idToken == null)
                throw new JsonSerializationException("MicroMetric JSON is missing the 'id' field required for polymorphism.");

            var metricId = (MicroMetric.ID)idToken.Value<int>();

            if (_typeMap.TryGetValue(metricId, out Type targetType))
            {
                var instance = Activator.CreateInstance(targetType, true);

                // Manual check for 'buffer' to avoid "Cannot create and populate list type" errors
                var bufferToken = jo["buffer"];
                if (bufferToken != null && bufferToken.Type != JTokenType.Null)
                {
                    var bufferField = typeof(MicroMetric).GetField("buffer", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (bufferField != null)
                    {
                        var bufferObj = bufferToken.ToObject(bufferField.FieldType, serializer);
                        bufferField.SetValue(instance, bufferObj);

                        // IMPORTANT: Remove 'buffer' from the JObject. 
                        // If we don't, serializer.Populate will try to process the 'buffer' field again,
                        // which often fails on internal collections or causes stream desync in large files.
                        jo.Remove("buffer");
                    }
                }

                // Create a sub-reader from the JObject to populate remaining fields (Mean, Variance, etc.)
                using (var subReader = jo.CreateReader())
                {
                    // Copy metadata/settings from the main reader to the sub-reader 
                    // to prevent 'Unexpected end of content' or format mismatches.
                    subReader.Culture = reader.Culture;
                    subReader.DateFormatString = reader.DateFormatString;
                    subReader.DateTimeZoneHandling = reader.DateTimeZoneHandling;

                    serializer.Populate(subReader, instance);
                }

                return instance;
            }

            throw new JsonSerializationException($"No concrete MicroMetric class found for ID: {metricId}");
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            // Building the JObject manually prevents infinite recursion when 
            // the class has the [JsonConverter] attribute.
            JObject jo = new JObject();
            Type type = value.GetType();

            if (value is MicroMetric mm)
            {
                jo.Add("id", (int)mm.id);
            }

            var members = type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(m => m.GetCustomAttribute<JsonPropertyAttribute>() != null ||
                           (m.GetCustomAttribute<JsonIgnoreAttribute>() == null && (m is FieldInfo || m is PropertyInfo)));

            foreach (var member in members)
            {
                if (member.Name == "id" || member is MethodBase || member is ConstructorInfo) continue;

                object memberValue = null;
                if (member is FieldInfo fi) memberValue = fi.GetValue(value);
                else if (member is PropertyInfo pi && pi.CanRead && pi.GetIndexParameters().Length == 0)
                    memberValue = pi.GetValue(value);

                if (memberValue != null)
                {
                    jo.Add(member.Name, JToken.FromObject(memberValue, serializer));
                }
            }

            jo.WriteTo(writer);
        }
    }
}