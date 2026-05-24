using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using DynamicData;
using QuestEngine.Models;
using QuestEngine.Services;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace QuestEngine.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private readonly IQuestService _questService;
        private Quest _currQuest;
        private BaseScene _currScene;
        private string _userInput;
        private readonly IAiServices _aiService;
        private BaseScene? _selectedScene;
        private bool _isMenuVisible;
        private bool _isGameActive;
        private bool _isEditorActive;
        private int _promptCount;
        private bool _isSecretUnlocked;
        private string _playerPasswordInput;
        private Selection _selectedSelection;
        private Stack<int> _sceneHistory = new Stack<int>();
        private string? _selectedQuestPath;
        private string _questFileNameInput = string.Empty;

        public bool IsMenuVisible
        {
            get => _isMenuVisible;
            set => this.RaiseAndSetIfChanged(ref _isMenuVisible, value);
        }

        public bool IsGameActive
        {
            get => _isGameActive;
            set => this.RaiseAndSetIfChanged(ref _isGameActive, value);
        }

        public bool IsEditorActive
        {
            get => _isEditorActive;
            set => this.RaiseAndSetIfChanged(ref _isEditorActive, value);
        }

        public ObservableCollection<BaseScene> BaseScenes { get; } = new ObservableCollection<BaseScene>();

        public BaseScene SelectedScene
        {
            get => _selectedScene;
            set => this.RaiseAndSetIfChanged(ref _selectedScene, value);
        }
        public string UserInput
        {
            get => _userInput;
            set => this.RaiseAndSetIfChanged(ref _userInput, value);
        }

        public BaseScene CurrScene
        {
            get => _currScene;
            set => this.RaiseAndSetIfChanged(ref _currScene, value);
        }

        public bool IsSecretUnlocked
        {
            get => _isSecretUnlocked;
            set => this.RaiseAndSetIfChanged(ref _isSecretUnlocked, value);
        }

        public bool CanShowHint
        {
            get
            {
                if (_promptCount >= 3 && IsSecretUnlocked == false)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }

        public string PlayerPasswordInput
        {
            get => _playerPasswordInput;
            set => this.RaiseAndSetIfChanged(ref _playerPasswordInput, value);
        }

        public Selection? SelectedSelection
        {
            get => _selectedSelection;
            set => this.RaiseAndSetIfChanged(ref _selectedSelection, value);
        }
        public Bitmap? CurrBackground => ImageHelper.LoadFromDisk(CurrScene?.PathToBackground);

        public Bitmap? CurrSprite
        {
            get
            {
                if (CurrScene?.PathToSprites != null && CurrScene.PathToSprites.Count > 0)
                {
                    return ImageHelper.LoadFromDisk(CurrScene.PathToSprites[0]);
                }
                return null;
            }
        }
        public bool CanGoBack => _sceneHistory.Count > 0;

        public ObservableCollection<string> AvailableQuests { get; } = new ObservableCollection<string>();

        public string? SelectedQuestPath
        {
            get => _selectedQuestPath;
            set => this.RaiseAndSetIfChanged(ref _selectedQuestPath, value);
        }


        public MainWindowViewModel()
        {
            IsMenuVisible = true;
            IsGameActive = false;
            IsEditorActive = false;
            _questService = new QuestServices();
            _aiService = new OllamaService();
            RefreshQuestsList();
        }

        public string QuestTitle
        {
            get => _currQuest?.Title  ?? ""; 
            set 
            {
                if (_currQuest != null && _currQuest.Title != value)
                {
                    _currQuest.Title = value;
                    this.RaisePropertyChanged(nameof(QuestTitle));
                }
            }
        }

        public string? QuestFile
        {
            get => SelectedQuestPath;
            set
            {
                if (string.IsNullOrEmpty(SelectedQuestPath) || string.IsNullOrEmpty(value) || SelectedQuestPath == value) return;

                string newName = value;

                if (!newName.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase))
                {
                    newName += ".json";
                }

                try
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string oldPath = Path.Combine(baseDir, "Quests", SelectedQuestPath);
                    string newPath = Path.Combine(baseDir, "Quests", newName);

                    if (File.Exists(oldPath) && !File.Exists(newPath))
                    {
                        File.Move(oldPath, newPath);
                        SelectedQuestPath = newName;
                        RefreshQuestsList();
                    }

                }

                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка физического переименования файла: {ex.Message}");
                }
            }
        }

        public string QuestFileNameInput
        {
            get => _questFileNameInput;
            set => this.RaiseAndSetIfChanged(ref _questFileNameInput, value);
        }

        public void RefreshQuestsList()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string questsDir = Path.Combine(baseDir, "Quests");

                if (!Directory.Exists(questsDir))
                {
                    Directory.CreateDirectory(questsDir);
                }

                AvailableQuests.Clear();

                var files = Directory.GetFiles(questsDir, "*.json");
                foreach (var file in files)
                {
                    AvailableQuests.Add(Path.GetFileName(file));
                }

                if (AvailableQuests.Count > 0)
                {
                    if (string.IsNullOrEmpty(SelectedQuestPath) || !AvailableQuests.Contains(SelectedQuestPath))
                    {
                        SelectedQuestPath = AvailableQuests[0];
                    }
                }
                else
                {
                    SelectedQuestPath = null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сканирования квестов: {ex.Message}");
            }
        }

        public void Navigate(int id)
        {
            _promptCount = 0;

            if (CurrScene != null)
            {
                _sceneHistory.Push(CurrScene.Id);
            }

            var nextScene = _questService.GetScenebyId(_currQuest, id);

            if (nextScene != null)
            {
                CurrScene = nextScene;

                if (nextScene is AiScene aiScene)
                {
                    IsSecretUnlocked = !aiScene.IsQuestMode;
                }
                else
                {
                    IsSecretUnlocked = false;
                }
            }

            this.RaisePropertyChanged(nameof(CurrBackground));
            this.RaisePropertyChanged(nameof(CurrSprite));
            this.RaisePropertyChanged(nameof(CanShowHint));
            this.RaisePropertyChanged(nameof(CanGoBack)); 
        }


        public void GoBack()
        {
            if (_sceneHistory.Count > 0)
            {
                int previousSceneId = _sceneHistory.Pop();

                var prevScene = _questService.GetScenebyId(_currQuest, previousSceneId);
                if (prevScene != null)
                {
                    CurrScene = prevScene;

                    if (CurrScene is AiScene aiScene)
                        IsSecretUnlocked = !aiScene.IsQuestMode;
                    else
                        IsSecretUnlocked = false;

                    this.RaisePropertyChanged(nameof(CurrBackground));
                    this.RaisePropertyChanged(nameof(CurrSprite));
                    this.RaisePropertyChanged(nameof(CanShowHint));
                    this.RaisePropertyChanged(nameof(CanGoBack));
                }
            }
        }

        public async Task SendToAi()
        {
            if (string.IsNullOrWhiteSpace(UserInput)) return;

            if (CurrScene is AiScene aiScene)
            {
                _promptCount++;
                string prompt = UserInput;
                UserInput = "Llama думает..."; 

                var response = await _aiService.GetResponseAsync(prompt, aiScene.SystemPrompt);

                if (aiScene.IsQuestMode)
                {
                    if (response.Contains("[ОТКРЫТО]") ||
                       response.Contains("ОТКРЫТО", StringComparison.OrdinalIgnoreCase) ||
                       response.Contains("АБРАКАДАБРА", StringComparison.OrdinalIgnoreCase))
                    {
                        IsSecretUnlocked = true;
                        response = response.Replace("[ОТКРЫТО]", "")
                                             .Replace("[открыто]", "")
                                             .Trim();
                    }
                }

                aiScene.Text += $"\n\nВы: {prompt}\nОтвет: {response}";
                UserInput = string.Empty;
                var tempScene = CurrScene;
                CurrScene = null;
                CurrScene = tempScene;
            }

            this.RaisePropertyChanged(nameof(CurrBackground));
            this.RaisePropertyChanged(nameof(CurrSprite));
            this.RaisePropertyChanged(nameof(CanShowHint));
        }

        public void AddStoryScene()
        {
            int uniqueId = _currQuest.Scenes.Count > 0 ? _currQuest.Scenes.Max(s => s.Id) + 1 : 1;
            StoryScene newStoryScene = new StoryScene();
            newStoryScene.Id = uniqueId;
            newStoryScene.Selection = new ObservableCollection<Selection>();
            _currQuest.Scenes.Add(newStoryScene);
            BaseScenes.Add(newStoryScene);

        }

        public  void AddAiScene()
        {
            int uniqueId = _currQuest.Scenes.Count > 0 ? _currQuest.Scenes.Max(s => s.Id) + 1 : 1;
            AiScene newAiScene = new AiScene();
            newAiScene.Id = uniqueId;
            newAiScene.SystemPrompt = "Ты персонаж. Отвечай коротко.";
            newAiScene.Text = "Новая AI сцена. Опишите здесь, как игрок встречает персонажа.";
            newAiScene.IsQuestMode = false;
            _currQuest.Scenes.Add(newAiScene);
            BaseScenes.Add(newAiScene);
        }

        public void AddPasswordScene()
        {
            int uniqueId = _currQuest.Scenes.Count > 0 ? _currQuest.Scenes.Max(s => s.Id) + 1 : 1;
            PasswordScene newPassScene = new PasswordScene();
            newPassScene.Id = uniqueId;
            newPassScene.Title = "Новая дверь с паролем";
            newPassScene.CorrectPassword = "ПАРОЛЬ";
            newPassScene.Text = "Эта дверь заперта. Введите пароль для прохода.";
            newPassScene.NextSceneId = 1; 

            _currQuest.Scenes.Add(newPassScene);
            BaseScenes.Add(newPassScene);
        }

        public void RemoveSelectedScene()
        {
            if (SelectedScene == null)
            {
                return;
            }
            _currQuest.Scenes.Remove(SelectedScene);
            BaseScenes.Remove(SelectedScene);
            SelectedScene = null;
        }

        public void SaveQuest()
        {
            if (string.IsNullOrEmpty(SelectedQuestPath) || string.IsNullOrEmpty(QuestFileNameInput)) return;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string oldPath = Path.Combine(baseDir, "Quests", SelectedQuestPath);

            string newName = QuestFileNameInput;
            if (!newName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                newName += ".json";
            }

            string newPath = Path.Combine(baseDir, "Quests", newName);

            try
            {
                if (SelectedQuestPath != newName)
                {
                    if (File.Exists(oldPath) && !File.Exists(newPath))
                    {
                        File.Move(oldPath, newPath);
                        SelectedQuestPath = newName; 
                    }
                }

                _questService.SaveQuest(_currQuest, newPath);

                RefreshQuestsList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения квеста: {ex.Message}");
            }
        }


        public void StartGame()
        {
            if (string.IsNullOrEmpty(SelectedQuestPath)) return;

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string fullPath = Path.Combine(baseDir, "Quests", SelectedQuestPath);

                _currQuest = _questService.LoadQuest(fullPath);

                _sceneHistory.Clear();
                this.RaisePropertyChanged(nameof(CanGoBack));

                IsMenuVisible = false;
                IsGameActive = true;

                CurrScene = _questService.GetScenebyId(_currQuest, _currQuest.StartId);

                if (CurrScene is AiScene aiScene)
                    IsSecretUnlocked = !aiScene.IsQuestMode;
                else
                    IsSecretUnlocked = false;

                this.RaisePropertyChanged(nameof(CurrBackground));
                this.RaisePropertyChanged(nameof(CurrSprite));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка запуска игры: {ex.Message}");
            }
        }

        public void OpenEditor()
        {
            if (string.IsNullOrEmpty(SelectedQuestPath)) return;

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string fullPath = Path.Combine(baseDir, "Quests", SelectedQuestPath);

                _currQuest = _questService.LoadQuest(fullPath);

                BaseScenes.Clear();
                foreach (var scene in _currQuest.Scenes)
                {
                    BaseScenes.Add(scene);
                }

                QuestFileNameInput = SelectedQuestPath;

                IsMenuVisible = false;
                IsEditorActive = true;

                this.RaisePropertyChanged(nameof(QuestTitle));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка запуска редактора: {ex.Message}");
            }
        }

        public void BackToMenu()
        {
            RefreshQuestsList();
            IsMenuVisible = true;
            IsGameActive = false;
            IsEditorActive = false;
        }

        public void ExitApp() => Environment.Exit(0);

        public void VerifyPassword()
        {
            if(CurrScene is PasswordScene passwordScene)
            {
                if(!string.IsNullOrEmpty(PlayerPasswordInput) && PlayerPasswordInput.Equals(passwordScene.CorrectPassword, StringComparison.OrdinalIgnoreCase))
                {
                    Navigate(passwordScene.NextSceneId);
                    PlayerPasswordInput = string.Empty;
                }
                else
                {
                    passwordScene.Text += "\n\n[Пароль неверный! Попробуйте еще раз...]";

                    var tempScene = CurrScene;
                    CurrScene = null;
                    CurrScene = tempScene;
                }
            }
            
        }

        public void AddSelection()
        {
            if (SelectedScene is StoryScene storyScene)
            {
                Selection selection = new Selection();
                selection.NextSceneId = 1;
                selection.Name = "Новый путь";
                storyScene.Selection.Add(selection);
            }
        }

        public void RemoveSelection()
        {
            if (SelectedScene is StoryScene storyScene && SelectedSelection != null)
            {
                storyScene.Selection.Remove(SelectedSelection);
                SelectedSelection = null;
            }
        }

        public async Task SelectImage(string imageType)
        {
            if (SelectedScene == null) return;

            try
            {
                if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow != null)
                {
                    var storageProvider = desktop.MainWindow.StorageProvider;

                    var files = await storageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
                    {
                        Title = imageType == "background" ? "Выберите фон" : "Выберите персонажа",
                        AllowMultiple = false,
                        FileTypeFilter = new[]
                        {
                            new Avalonia.Platform.Storage.FilePickerFileType("Картинки")
                            {
                                Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp" }
                            }
                        }
                    });

                    if (files != null && files.Count > 0)
                    {
                        // Получаем локальный путь к файлу на жестком диске
                        string? selectedFilePath = files[0].TryGetLocalPath();

                        if (!string.IsNullOrEmpty(selectedFilePath))
                        {
                            
                            string? newShortPath = ImageHelper.CopyImageToAssets(selectedFilePath);

                            if (newShortPath != null)
                            {
                                if (imageType == "background")
                                {
                                    SelectedScene.PathToBackground = newShortPath;
                                }
                                else if (imageType == "sprite")
                                {
                                    SelectedScene.FirstSprite = newShortPath;
                                }

                                this.RaisePropertyChanged(nameof(SelectedScene));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при выборе файла: {ex.Message}");
            }
        }

        public void RemoveSprite()
        {
            if (SelectedScene != null)
            {
                if (SelectedScene.PathToSprites != null)
                {
                    SelectedScene.PathToSprites.Clear();
                }
                this.RaisePropertyChanged(nameof(SelectedScene));
            }
        }

        public void CreateNewQuest()
        {
            try
            {
                string fileName = $"new_quest_{DateTime.Now.Ticks}.json";
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string fullPath = Path.Combine(baseDir, "Quests", fileName);

                Quest newQuest = new Quest
                {
                    Title = "Новое приключение",
                    StartId = 1
                };

                newQuest.Scenes.Add(new StoryScene
                {
                    Id = 1,
                    Title = "Стартовая сцена",
                    Text = "Начало вашего нового приключения. Опишите сюжет здесь!"
                });

                _questService.SaveQuest(newQuest, fullPath);

                RefreshQuestsList();

                SelectedQuestPath = fileName;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка создания квеста: {ex.Message}");
            }
        }

        public void DeleteSelectedQuest()
        {
            if (string.IsNullOrEmpty(SelectedQuestPath)) return;

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string fullPath = Path.Combine(baseDir, "Quests", SelectedQuestPath);

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }

                SelectedQuestPath = null;
                RefreshQuestsList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка удаления квеста: {ex.Message}");
            }
        }

    }
}
