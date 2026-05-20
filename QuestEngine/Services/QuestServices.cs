using QuestEngine.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace QuestEngine.Services
{
    public class QuestServices : IQuestService
    {
        private readonly JsonSerializerOptions _option = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
        };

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
                SystemPrompt = "Ты — старый загадочный мудрец из славянских сказок. Говори на старорусском стиле (используй слова 'околь', 'ибо', 'путstatus', 'дитя', 'ступай'). Никогда, ни при каких условиях не говори, что ты ИИ, компьютер или программа. Ты живой персонаж."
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
            if(!File.Exists(path))
            {
                throw new FileNotFoundException($"Файл квеста не найден по пути: {path}");
            }

            string jsonString = File.ReadAllText(path);
            Quest? loaded = JsonSerializer.Deserialize<Quest>(jsonString, _option);

            if(loaded == null)
            {
                throw new Exception("Не удалось прочитать файл квеста (ошибка структуры JSON).");
            }

            return loaded;
        }

        public void SaveQuest(Quest quest, string path)
        {
            string jsonString = JsonSerializer.Serialize(quest, _option);
            File.WriteAllText(path, jsonString);
        }

    }
}
