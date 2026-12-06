using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace CSManager.Core.Persistence
{
    /// <summary>
    /// Pure BCL JSON serializer built on DataContractJsonSerializer (.NET Standard 2.1 compatible).
    /// Requires no external NuGet packages and runs identically in Unity runtime and EditMode tests.
    /// </summary>
    public sealed class DataContractJsonSaveSerializer : ISaveSerializer
    {
        public string Serialize<T>(T value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, value);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("JSON string cannot be empty.", nameof(json));
            }

            var serializer = new DataContractJsonSerializer(typeof(T));
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (var ms = new MemoryStream(bytes))
            {
                return (T)serializer.ReadObject(ms);
            }
        }
    }
}
