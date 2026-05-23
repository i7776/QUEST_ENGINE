using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using DynamicData;
using QuestEngine.Models;
using QuestEngine.Services;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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


        public MainWindowViewModel()
        {
            IsMenuVisible = true;
            IsGameActive = false;
            IsEditorActive = false;
            _questService = new QuestServices();
            _aiService = new OllamaService();
            BaseScenes.Clear();
            try
            {
                _currQuest = _questService.LoadQuest("quest.json");
                foreach (var scene in _currQuest.Scenes)
                {
                    BaseScenes.Add(scene);
                }
                CurrScene = _questService.GetScenebyId(_currQuest, _currQuest.StartId);
            }
            catch (Exception ex)
            {
                _currQuest = _questService.GetQuest();
                foreach (var scene in _currQuest.Scenes)
                {
                    BaseScenes.Add(scene);
                }
                CurrScene = _questService.GetScenebyId(_currQuest, 1);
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
            // Если в истории есть хотя бы одна запись
            if (_sceneHistory.Count > 0)
            {
                // Достаем последний сохраненный ID и удаляем его из истории
                int previousSceneId = _sceneHistory.Pop();

                // Переходим на эту сцену (без сохранения её в историю снова!)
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
            _questService.SaveQuest(_currQuest, "quest.json");
        }

        public void StartGame()
        {
            _sceneHistory.Clear();
            this.RaisePropertyChanged(nameof(CanGoBack));
            IsMenuVisible = false;
            IsGameActive = true;
            if (CurrScene is AiScene aiScene)
            {
                IsSecretUnlocked = !aiScene.IsQuestMode;
            }
            else
            {
                IsSecretUnlocked = false;
            }
        }

        public void OpenEditor()
        {
            IsMenuVisible = false;
            IsEditorActive = true;
        }

        public void BackToMenu()
        {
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
    }
}
