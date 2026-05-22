using System;
using System.Collections.Generic;
using System.Text;

namespace QuestEngine.Models
{
    public class PasswordScene : BaseScene
    {
        public string CorrectPassword { get; set; } = string.Empty;

        public int NextSceneId { get; set; }
    }
}
