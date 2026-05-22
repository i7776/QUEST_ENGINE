using System;
using System.Collections.Generic;
using System.Text;

namespace QuestEngine.Models
{
    public class AiScene : BaseScene
    {
        public string SystemPrompt { get; set; }
        public bool IsQuestMode { get; set; }
        public int NextSceneId { get; set; }

    }
}
