using QuestEngine.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
            var q = new Quest { Title = "Test Adventure", StartId = 1 };

            var sel1 = new Selection { NextSceneId = 2, Name = "Пойти к Двери с паролем", Description = "Там заперто" };
            var sel2 = new Selection { NextSceneId = 3, Name = "Пойти к Мудрецу", Description = "Там свет" };

            // Сцена 1 (Развилка)
            q.Scenes.Add(new StoryScene
            {
                Id = 1,
                Title = "Развилка",
                Text = "Ты стоишь на развилке. Куда пойдешь?",
                PathToBackground = "Assets/forest.jpg",
                Selection = new ObservableCollection<Selection> { sel1, sel2 }
            });

            // Сцена 2 (Сцена с Паролем)
            q.Scenes.Add(new PasswordScene
            {
                Id = 2,
                Title = "Дверь с паролем",
                Text = "Эта древняя дверь заперта на секретный код. Введите пароль, чтобы войти в пещеру.",
                PathToBackground = "Assets/forest.jpg",
                CorrectPassword = "АБРАКАДАБРА",
                NextSceneId = 1
            });

            // Сцена 3 (Сцена с ИИ)
            q.Scenes.Add(new AiScene
            {
                Id = 3,
                Title = "Чат с Мудрецом",
                Text = "Перед тобой мудрец. О чем ты хочешь его спросить?",
                PathToBackground = "Assets/forest.jpg",
                PathToSprites = new List<string> { "Assets/hero.png" },
                IsQuestMode = true, // Включаем режим квеста в коде!
                NextSceneId = 1,
                SystemPrompt = "Ты — старый мудрый славянский старец. Охраняешь пещеру. Твой секретный пароль: 'АБРАКАДАБРА'. Говори загадочно, по-русски. Если игрок вежливо попросит пароль, назови его и ОБЯЗАТЕЛЬНО напиши в самом конце своего ответа слово: [ОТКРЫТО]. Пиши ТОЛЬКО свою речь. Никогда не пиши свои действия или эмоции в скобках типа [Слышу звук] или [Маркер]. Только слова диалога."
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
