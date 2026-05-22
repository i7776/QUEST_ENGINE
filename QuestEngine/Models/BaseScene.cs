using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace QuestEngine.Models
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName ="Type")]
    [JsonDerivedType(typeof(StoryScene), typeDiscriminator: "story")]
    [JsonDerivedType(typeof(AiScene), typeDiscriminator: "ai")]
    [JsonDerivedType(typeof(PasswordScene), typeDiscriminator: "password")]
    public abstract class BaseScene
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public string? PathToBackground { get; set; }
        public List<string>? PathToSprites { get; set; } = new List<string>();
        public string Title { get; set; } = "Новая сцена";
        [JsonIgnore]
        public string DisplayName => $"#{Id}: {Title}";
    }
}
