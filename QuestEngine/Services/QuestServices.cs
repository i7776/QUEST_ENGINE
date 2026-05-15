using QuestEngine.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace QuestEngine.Services
{
    public class QuestServices : IQuestService
    {
        public Quest GetQuest()
        {
            var q = new Quest { Title = "Test Adventure" };
            var sel1 = new Selection { NextSceneId = 2, Name = "Пойти налево", Description = "Там темно" };
            var sel2 = new Selection { NextSceneId = 3, Name = "Пойти направо", Description = "Там свет" };
            q.Scenes.Add(new StoryScene
            {
                Id = 1,
                Text = "Ты стоишь на развилке. Куда пойдешь?",
                Selection = new List<Selection> { sel1, sel2 } 
            });

            q.Scenes.Add(new StoryScene
            {
                Id = 2,
                Text = "Ты зашел в тупик. Придется вернуться.",
                Selection = new List<Selection>
                {
                    new Selection { NextSceneId = 1, Name = "Назад", Description = "" }
                }
            });

            q.Scenes.Add(new AiScene
            {
                Id = 3,
                Text = "Перед тобой мудрец. О чем ты хочешь его спросить?",
                SystemPrompt = "Ты — мудрый старец из леса. Отвечай загадками."
            });

            return q;
        }

        public BaseScene GetScenebyId(Quest quest, int id)
        {
            var scene = quest.Scenes.FirstOrDefault(s =>  s.Id == id);
            return scene;
        }

        public Quest LoadQuest(string path)
        {
            throw new NotImplementedException();
        }

        public void SaveQuest(Quest quest, string path)
        {
            throw new NotImplementedException();
        }

    }
}
