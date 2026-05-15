using System;
using System.Collections.Generic;
using System.Text;

namespace QuestEngine.Models
{
    public class Quest
    {
        public string Title { get; set; }
        public string Autor { get; set; }
        public List<BaseScene> Scenes { get; set; } = new List<BaseScene>();
        public int StartId { get; set; }
    }
}
