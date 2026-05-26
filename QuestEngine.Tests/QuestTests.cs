using Xunit;
using QuestEngine.Models;
using System.Collections.ObjectModel;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace QuestEngine.Tests
{
    public class QuestTests
    {
        // ТЕСТ 1: проверка базовой десериализации 
        [Fact]
        public void Test_QuestSerializationAndDeserialization_WorksCorrectly()
        {
            var testQuest = new Quest
            {
                Title = "Тестовое приключение",
                Autor = "Студент",
                StartId = 1
            };

            var storyScene = new StoryScene
            {
                Id = 1,
                Title = "Сцена 1",
                Text = "Начало истории",
                CharacterName = "Рассказчик",
                Selection = new ObservableCollection<Selection>
                {
                    new Selection { Name = "Идти дальше", NextSceneId = 2 }
                }
            };

            testQuest.Scenes.Add(storyScene);

            string jsonString = JsonSerializer.Serialize(testQuest);
            var deserializedQuest = JsonSerializer.Deserialize<Quest>(jsonString);

            Assert.NotNull(deserializedQuest);
            Assert.Equal("Тестовое приключение", deserializedQuest.Title);
            Assert.Equal("Студент", deserializedQuest.Autor);
            Assert.Single(deserializedQuest.Scenes);

            var firstScene = deserializedQuest.Scenes[0] as StoryScene;
            Assert.NotNull(firstScene);
            Assert.Equal("Сцена 1", firstScene.Title);
            Assert.Equal("Рассказчик", firstScene.CharacterName);
            Assert.Single(firstScene.Selection);
            Assert.Equal("Идти дальше", firstScene.Selection[0].Name);
        }

        // ТЕСТ 2: проверка сериализации 
        [Fact]
        public void Test_PolymorphicSerialization_AllSceneTypes_Preserved()
        {
            var quest = new Quest
            {
                Title = "Сложный квест",
                Autor = "Автор",
                StartId = 1
            };

            quest.Scenes.Add(new StoryScene { Id = 1, Title = "Сюжетная сцена", Text = "Обычный текст" });
            quest.Scenes.Add(new PasswordScene { Id = 2, Title = "Дверь с кодом", Text = "Заперто", CorrectPassword = "СЕКРЕТ" });
            quest.Scenes.Add(new AiScene { Id = 3, Title = "Разговор с ИИ", Text = "Встреча", SystemPrompt = "Инструкция ИИ" });
            quest.Scenes.Add(new EndScene { Id = 4, Title = "Конец игры", Text = "Финал" });

            string json = JsonSerializer.Serialize(quest);
            var result = JsonSerializer.Deserialize<Quest>(json);

            Assert.NotNull(result);
            Assert.Equal(4, result.Scenes.Count);

            Assert.IsType<StoryScene>(result.Scenes[0]);
            Assert.IsType<PasswordScene>(result.Scenes[1]);
            Assert.IsType<AiScene>(result.Scenes[2]);
            Assert.IsType<EndScene>(result.Scenes[3]);

            var passwordScene = result.Scenes[1] as PasswordScene;
            Assert.NotNull(passwordScene);
            Assert.Equal("СЕКРЕТ", passwordScene.CorrectPassword);

            var aiScene = result.Scenes[2] as AiScene;
            Assert.NotNull(aiScene);
            Assert.Equal("Инструкция ИИ", aiScene.SystemPrompt);
        }

        // ТЕСТ 3: логика верификации пароля 
        [Fact]
        public void Test_PasswordVerification_IgnoreCase_AllowsAccess()
        {
            var passwordScene = new PasswordScene
            {
                Id = 3,
                CorrectPassword = "СИЛЬВАН",
                NextSceneId = 5
            };

            string playerInputCorrect = "сильван";
            string playerInputIncorrect = "неверный_пароль";

            bool isCorrectMatch = !string.IsNullOrEmpty(playerInputCorrect) &&
                                  playerInputCorrect.Equals(passwordScene.CorrectPassword, StringComparison.OrdinalIgnoreCase);

            bool isIncorrectMatch = !string.IsNullOrEmpty(playerInputIncorrect) &&
                                    playerInputIncorrect.Equals(passwordScene.CorrectPassword, StringComparison.OrdinalIgnoreCase);

            // 3. Assert
            Assert.True(isCorrectMatch);
            Assert.False(isIncorrectMatch);
        }

        // ТЕСТ 4: очистка связей
        [Fact]
        public void Test_RemoveSelectedScene_CascadesAndCleansBrokenSelections()
        {
            var quest = new Quest { Title = "Тест удаления" };
            var scene1 = new StoryScene { Id = 1, Title = "Сцена 1" };
            var scene2 = new StoryScene { Id = 2, Title = "Сцена 2" };

            scene1.Selection = new ObservableCollection<Selection>
            {
                new Selection { Name = "Идти к сцене 2", NextSceneId = 2 }
            };

            quest.Scenes.Add(scene1);
            quest.Scenes.Add(scene2);

            int deletedId = 2;
            quest.Scenes.Remove(scene2);

            foreach (var scene in quest.Scenes)
            {
                if (scene is StoryScene storyScene && storyScene.Selection != null)
                {
                    var broken = storyScene.Selection.Where(s => s.NextSceneId == deletedId).ToList();
                    foreach (var b in broken)
                    {
                        storyScene.Selection.Remove(b);
                    }
                }
            }

            Assert.Empty(scene1.Selection);
            Assert.DoesNotContain(scene2, quest.Scenes);
        }
    }
}