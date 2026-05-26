using System;
using System.Collections.Generic;
using System.Text;
using ReactiveUI; 

namespace QuestEngine.Models
{
    public class Selection : ReactiveObject 
    {
        private int _nextSceneId;
        private string _name = string.Empty;
        private string? _description;

        public int NextSceneId
        {
            get => _nextSceneId;
            set => this.RaiseAndSetIfChanged(ref _nextSceneId, value);
        }

        public string Name
        {
            get => _name;
            set => this.RaiseAndSetIfChanged(ref _name, value);
        }

        public string? Description
        {
            get => _description;
            set => this.RaiseAndSetIfChanged(ref _description, value);
        }
    }
}