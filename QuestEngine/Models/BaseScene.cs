using System;
using System.Collections.Generic;
using System.Text;

namespace QuestEngine.Models
{
    public abstract class BaseScene
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public string? PathToBackground { get; set; }
        public List<string>? PathToSprites { get; set; } = new List<string>();
    }
}
