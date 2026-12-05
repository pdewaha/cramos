using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{

    /// <summary>
    /// Future-proof converter using reflection to handle dynamic IBarStrategy types.
    /// </summary>
    public class BarsConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => typeof(Bars).IsAssignableFrom(objectType);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            JObject jo = JObject.Load(reader);

            // Reconstruct Strategy from metadata
            JToken stratNode = jo["Strategy"];
            string typeName = stratNode["$type"].Value<string>();
            Type stratType = Type.GetType(typeName);
            IBarStrategy strategy = (IBarStrategy)stratNode.ToObject(stratType, serializer);

            var bars = new Bars(strategy);

            // Walk the fields to hydrate state (current accumulator, buffer indices, etc.)
            Type type = bars.GetType();
            while (type != null && type != typeof(object))
            {
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (field.Name == "_strategy" || field.Name == "_runningMetrics") continue;
                    var token = jo[field.Name];
                    if (token != null) field.SetValue(bars, token.ToObject(field.FieldType, serializer));
                }
                type = type.BaseType;
            }
            return bars;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var bars = (Bars)value;
            JObject jo = new JObject();

            // Serialize Strategy with assembly-qualified name for reconstruction
            var strategyField = typeof(Bars).GetField("_strategy", BindingFlags.NonPublic | BindingFlags.Instance);
            var strategy = (IBarStrategy)strategyField.GetValue(bars);
            JObject stratObj = JObject.FromObject(strategy, serializer);
            stratObj.AddFirst(new JProperty("$type", strategy.GetType().AssemblyQualifiedName));
            jo.Add("Strategy", stratObj);

            // Serialize internal fields from Bars and PreAllocatedRingBuffer
            Type type = value.GetType();
            while (type != null && type != typeof(object))
            {
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (field.Name == "_strategy" || field.Name == "_runningMetrics" || jo.ContainsKey(field.Name)) continue;
                    var val = field.GetValue(value);
                    jo.Add(field.Name, val == null ? JValue.CreateNull() : JToken.FromObject(val, serializer));
                }
                type = type.BaseType;
            }
            jo.WriteTo(writer);
        }
    }
}