using QuestEngine.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuestEngine.Services
{
    public interface IQuestService
    {
        public Quest GetQuest();
        public BaseScene GetScenebyId(Quest quest, int id);
        public Quest LoadQuest(string path);
        public void SaveQuest(Quest quest, string path);

    }
}
