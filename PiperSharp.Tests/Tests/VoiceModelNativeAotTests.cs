using System.Text.Json;
using System.Text.Json.Serialization;
using NUnit.Framework;
using PiperSharp.Models;

namespace PiperSharp.Tests.Tests
{
    [JsonSerializable(typeof(VoiceModel))]
    [JsonSerializable(typeof(List<VoiceModel>))]
    [JsonSerializable(typeof(Dictionary<string, VoiceModel>))]
    internal partial class VoiceModelTestJsonContext : JsonSerializerContext
    {
    }

    [TestFixture]
    public class VoiceModelNativeAotTests
    {
        private const string SampleVoiceModelJson = """
            {
              "key": "en_US-lessac-medium",
              "name": "lessac",
              "num_speakers": 1,
              "speaker_id_map": {
                "speaker_0": 0
              },
              "files": {
                "en/en_US/lessac/medium/en_US-lessac-medium.onnx": {
                  "size_bytes": 63201294,
                  "md5_digest": "9d8a5e0d4c2f7a1b3e4f5a6b7c8d9e0f"
                },
                "en/en_US/lessac/medium/en_US-lessac-medium.onnx.json": {
                  "size_bytes": 4882,
                  "md5_digest": "1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d"
                }
              },
              "language": {
                "code": "en_US",
                "family": "en",
                "name_english": "English"
              },
              "audio": {
                "quality": "medium",
                "sample_rate": 22050
              }
            }
            """;

        [Test]
        public void VoiceModel_RoundTrip_WithSourceGeneratedJsonSerializerContext()
        {
            var model = JsonSerializer.Deserialize(
                SampleVoiceModelJson,
                VoiceModelTestJsonContext.Default.VoiceModel);

            Assert.That(model, Is.Not.Null);
            Assert.That(model!.Key, Is.EqualTo("en_US-lessac-medium"));
            Assert.That(model.Name, Is.EqualTo("lessac"));
            Assert.That(model.NumSpeakers, Is.EqualTo(1));
            Assert.That(model.SpeakerIdMap["speaker_0"], Is.EqualTo(0));
            Assert.That(model.Language.Code, Is.EqualTo("en_US"));
            Assert.That(model.Language.Family, Is.EqualTo("en"));
            Assert.That(model.Language.Name, Is.EqualTo("English"));
            Assert.That(model.Audio, Is.Not.Null);
            Assert.That(model.Audio!.Quality, Is.EqualTo(VoiceQuality.Medium));
            Assert.That(model.Audio.SampleRate, Is.EqualTo(22050u));
            Assert.That(model.Files, Has.Count.EqualTo(2));

            const string onnxKey = "en/en_US/lessac/medium/en_US-lessac-medium.onnx";
            Assert.That(model.Files.ContainsKey(onnxKey), Is.True);
            Assert.That(model.Files[onnxKey].GetProperty("size_bytes").GetInt64(), Is.EqualTo(63201294L));
            Assert.That(
                model.Files[onnxKey].GetProperty("md5_digest").GetString(),
                Is.EqualTo("9d8a5e0d4c2f7a1b3e4f5a6b7c8d9e0f"));

            var serialized = JsonSerializer.Serialize(
                model,
                VoiceModelTestJsonContext.Default.VoiceModel);

            var roundTripped = JsonSerializer.Deserialize(
                serialized,
                VoiceModelTestJsonContext.Default.VoiceModel);

            Assert.That(roundTripped, Is.Not.Null);
            Assert.That(roundTripped!.Key, Is.EqualTo(model.Key));
            Assert.That(roundTripped.Audio, Is.Not.Null);
            Assert.That(roundTripped.Audio!.Quality, Is.EqualTo(VoiceQuality.Medium));
            Assert.That(roundTripped.Audio.SampleRate, Is.EqualTo(22050u));
            Assert.That(roundTripped.Files.Keys, Is.EquivalentTo(model.Files.Keys));
            Assert.That(roundTripped.Files[onnxKey].GetProperty("size_bytes").GetInt64(), Is.EqualTo(63201294L));
            Assert.That(
                roundTripped.Files[onnxKey].GetProperty("md5_digest").GetString(),
                Is.EqualTo("9d8a5e0d4c2f7a1b3e4f5a6b7c8d9e0f"));

            roundTripped.ModelLocation = Path.Join("models", roundTripped.Key);
            Assert.That(
                roundTripped.GetModelLocation(),
                Does.Contain("en_US-lessac-medium.onnx"));
        }

        [Test]
        public void VoiceModelCollections_RoundTrip_WithSourceGeneratedJsonSerializerContext()
        {
            var dictJson = $"{{\"en_US-lessac-medium\": {SampleVoiceModelJson}}}";
            var modelsByKey = JsonSerializer.Deserialize(
                dictJson,
                VoiceModelTestJsonContext.Default.DictionaryStringVoiceModel);

            Assert.That(modelsByKey, Is.Not.Null);
            Assert.That(modelsByKey, Has.Count.EqualTo(1));
            Assert.That(modelsByKey!["en_US-lessac-medium"].Key, Is.EqualTo("en_US-lessac-medium"));

            var list = new List<VoiceModel> { modelsByKey["en_US-lessac-medium"] };
            var serializedList = JsonSerializer.Serialize(
                list,
                VoiceModelTestJsonContext.Default.ListVoiceModel);
            var deserializedList = JsonSerializer.Deserialize(
                serializedList,
                VoiceModelTestJsonContext.Default.ListVoiceModel);

            Assert.That(deserializedList, Is.Not.Null);
            Assert.That(deserializedList, Has.Count.EqualTo(1));
            Assert.That(deserializedList![0].Key, Is.EqualTo("en_US-lessac-medium"));
            Assert.That(deserializedList[0].Audio!.Quality, Is.EqualTo(VoiceQuality.Medium));
        }

        [TestCase("x_low", VoiceQuality.X_Low)]
        [TestCase("low", VoiceQuality.Low)]
        [TestCase("medium", VoiceQuality.Medium)]
        [TestCase("high", VoiceQuality.High)]
        public void VoiceAudio_Quality_RoundTripsAllEnumValues(string jsonQuality, VoiceQuality expectedQuality)
        {
            var json = SampleVoiceModelJson.Replace("\"medium\"", $"\"{jsonQuality}\"");

            var model = JsonSerializer.Deserialize(
                json,
                VoiceModelTestJsonContext.Default.VoiceModel);

            Assert.That(model, Is.Not.Null);
            Assert.That(model!.Audio, Is.Not.Null);
            Assert.That(model.Audio!.Quality, Is.EqualTo(expectedQuality));

            var serialized = JsonSerializer.Serialize(
                model,
                VoiceModelTestJsonContext.Default.VoiceModel);
            var roundTripped = JsonSerializer.Deserialize(
                serialized,
                VoiceModelTestJsonContext.Default.VoiceModel);

            Assert.That(roundTripped!.Audio!.Quality, Is.EqualTo(expectedQuality));
        }
    }
}
