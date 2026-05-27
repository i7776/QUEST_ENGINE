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
        private string _title = "Новая сцена";
        private string _text = string.Empty;
        private string? _characterName = string.Empty;

        public int Id { get; set; }

        public string Text
        {
            get => _text;
            set => this.RaiseAndSetIfChanged(ref _text, value);
        }

        public string? PathToBackground { get; set; }
        public List<string>? PathToSprites { get; set; } = new List<string>();

        public string Title
        {
            get => _title;
            set
            {
                this.RaiseAndSetIfChanged(ref _title, value);
                this.RaisePropertyChanged(nameof(DisplayName));
            }
        }

        public string? CharacterName
        {
            get => _characterName;
            set => this.RaiseAndSetIfChanged(ref _characterName, value);
        }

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