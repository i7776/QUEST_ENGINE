using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;
using ReactiveUI; 

namespace QuestEngine.Models
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "Type")]
    [JsonDerivedType(typeof(StoryScene), typeDiscriminator: "story")]
    [JsonDerivedType(typeof(AiScene), typeDiscriminator: "ai")]
    [JsonDerivedType(typeof(PasswordScene), typeDiscriminator: "password")]
    [JsonDerivedType(typeof(EndScene), typeDiscriminator: "end")]
    public abstract class BaseScene : ReactiveObject 
    {
        private double _visualX;
        private double _visualY;

        public int Id { get; set; }
        public string Text { get; set; }
        public string? PathToBackground { get; set; }
        public List<string>? PathToSprites { get; set; } = new List<string>();
        public string Title { get; set; } = "Новая scene";

        public string? CharacterName { get; set; } = string.Empty;

        [JsonIgnore]
        public string DisplayName => $"#{Id}: {Title}";

        [JsonIgnore]
        public double VisualX
        {
            get => _visualX;
            set => this.RaiseAndSetIfChanged(ref _visualX, value);
        }

        [JsonIgnore]
        public double VisualY
        {
            get => _visualY;
            set => this.RaiseAndSetIfChanged(ref _visualY, value);
        }

        [JsonIgnore]
        public string? FirstSprite
        {
            get
            {
                if (PathToSprites != null && PathToSprites.Count > 0) return PathToSprites[0];
                return "";
            }
            set
            {
                if (PathToSprites == null) PathToSprites = new List<string>();
                if (PathToSprites.Count == 0) PathToSprites.Add(value ?? "");
                else PathToSprites[0] = value ?? "";
            }
        }
    }
}