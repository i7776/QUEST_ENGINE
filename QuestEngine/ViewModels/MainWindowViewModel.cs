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
using Avalonia;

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
        private BaseScene? _activeParentScene;
        private bool _isParentSelectorVisible;

        // Переменные черновика ИИ
        private string _draftChoiceText = string.Empty;
        private string _draftSceneText = string.Empty;
        private string _draftComment = string.Empty;
        private bool _isDraftVisible;
        private bool _isAiGenerating;
        private bool _isChatLoading;

        // Новые переменные для гибкого управления черновиком
        private string _activeDraftType = string.Empty; // Хранит тип текущего драфта
        private string _draftChoiceLabel = "Текст кнопки:";
        private string _draftSceneLabel = "Текст сцены:";
        private bool _isDraftChoiceVisible = true;
        private bool _isDraftApproveContinuationVisible = true;
        private bool _isDraftApproveFillStoryVisible = false;
        private bool _isDraftApprovePasswordVisible = false;
        private bool _isDraftApproveAiVisible = false;
        private bool _isGraphVisible = true;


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

        public BaseScene? SelectedScene
        {
            get => _selectedScene;
            set
            {
                this.RaiseAndSetIfChanged(ref _selectedScene, value);

                IsDraftVisible = false;
                DraftComment = string.Empty;
                DraftChoiceText = string.Empty;
                DraftSceneText = string.Empty;

                ParentScenes.Clear();
                if (value != null && _currQuest != null && _currQuest.Scenes != null)
                {
                    foreach (var scene in _currQuest.Scenes)
                    {
                        if (scene is StoryScene storyScene && storyScene.Selection != null)
                        {
                            if (storyScene.Selection.Any(sel => sel.NextSceneId == value.Id))
                            {
                                ParentScenes.Add(scene);
                            }
                        }
                        else if (scene is AiScene aiScene && aiScene.NextSceneId == value.Id)
                        {
                            ParentScenes.Add(scene);
                        }
                        else if (scene is PasswordScene passwordScene && passwordScene.NextSceneId == value.Id)
                        {
                            ParentScenes.Add(scene);
                        }
                    }
                }

                IsParentSelectorVisible = ParentScenes.Count > 1 && value is not EndScene;
                ActiveParentScene = ParentScenes.FirstOrDefault();
            }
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

        // Геттеры и сеттеры для управления драфтом в XAML
        public string DraftChoiceText
        {
            get => _draftChoiceText;
            set => this.RaiseAndSetIfChanged(ref _draftChoiceText, value);
        }

        public string DraftSceneText
        {
            get => _draftSceneText;
            set => this.RaiseAndSetIfChanged(ref _draftSceneText, value);
        }

        public string DraftComment
        {
            get => _draftComment;
            set => this.RaiseAndSetIfChanged(ref _draftComment, value);
        }

        public bool IsDraftVisible
        {
            get => _isDraftVisible;
            set => this.RaiseAndSetIfChanged(ref _isDraftVisible, value);
        }

        public bool IsAiGenerating
        {
            get => _isAiGenerating;
            set => this.RaiseAndSetIfChanged(ref _isAiGenerating, value);
        }

        public bool IsChatLoading
        {
            get => _isChatLoading;
            set => this.RaiseAndSetIfChanged(ref _isChatLoading, value);
        }

        public string DraftChoiceLabel
        {
            get => _draftChoiceLabel;
            set => this.RaiseAndSetIfChanged(ref _draftChoiceLabel, value);
        }

        public string DraftSceneLabel
        {
            get => _draftSceneLabel;
            set => this.RaiseAndSetIfChanged(ref _draftSceneLabel, value);
        }

        public bool IsDraftChoiceVisible
        {
            get => _isDraftChoiceVisible;
            set => this.RaiseAndSetIfChanged(ref _isDraftChoiceVisible, value);
        }

        public bool IsDraftApproveContinuationVisible
        {
            get => _isDraftApproveContinuationVisible;
            set => this.RaiseAndSetIfChanged(ref _isDraftApproveContinuationVisible, value);
        }

        public bool IsDraftApproveFillStoryVisible
        {
            get => _isDraftApproveFillStoryVisible;
            set => this.RaiseAndSetIfChanged(ref _isDraftApproveFillStoryVisible, value);
        }

        public bool IsDraftApprovePasswordVisible
        {
            get => _isDraftApprovePasswordVisible;
            set => this.RaiseAndSetIfChanged(ref _isDraftApprovePasswordVisible, value);
        }

        public bool IsDraftApproveAiVisible
        {
            get => _isDraftApproveAiVisible;
            set => this.RaiseAndSetIfChanged(ref _isDraftApproveAiVisible, value);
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
            get => _currQuest?.Title ?? "";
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

        public ObservableCollection<BaseScene> ParentScenes { get; } = new ObservableCollection<BaseScene>();

        public BaseScene? ActiveParentScene
        {
            get => _activeParentScene;
            set => this.RaiseAndSetIfChanged(ref _activeParentScene, value);
        }

        public bool IsParentSelectorVisible
        {
            get => _isParentSelectorVisible;
            set => this.RaiseAndSetIfChanged(ref _isParentSelectorVisible, value);
        }

        public bool IsGraphVisible
        {
            get => _isGraphVisible;
            set => this.RaiseAndSetIfChanged(ref _isGraphVisible, value);
        }

        public ObservableCollection<GraphLink> GraphLinks { get; } = new ObservableCollection<GraphLink>();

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
                UserInput = string.Empty;

                IsChatLoading = true;
                string strictSystemPrompt = aiScene.SystemPrompt + "\nВАЖНО: Пиши СТРОГО на русском языке. Использование английского языка полностью запрещено!";

                try
                {
                    var response = await _aiService.GetResponseAsync(prompt, strictSystemPrompt);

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
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка чата: {ex.Message}");
                }
                finally
                {
                    IsChatLoading = false;
                }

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
            newStoryScene.Title = $"Новая сцена {uniqueId}";
            newStoryScene.Text = "Описание новой сюжетной сцены..."; // Задаем стартовый текст

            newStoryScene.Selection = new ObservableCollection<Selection>
    {
        new Selection { Name = "Идти дальше", NextSceneId = uniqueId + 1 }
    };

            if (SelectedScene is StoryScene currentStoryScene && currentStoryScene.Selection != null)
            {
                var defaultSelection = currentStoryScene.Selection.FirstOrDefault(sel => sel.Name == "Идти дальше" || sel.NextSceneId == currentStoryScene.Id + 1);
                if (defaultSelection != null)
                {
                    defaultSelection.NextSceneId = uniqueId;
                }
            }

            _currQuest.Scenes.Add(newStoryScene);
            BaseScenes.Add(newStoryScene);

            SelectedScene = newStoryScene; // МГНОВЕННО переключаем фокус редактора на новую сцену!
            CalculateGraphCoordinates();
        }

        public void AddAiScene()
        {
            int uniqueId = _currQuest.Scenes.Count > 0 ? _currQuest.Scenes.Max(s => s.Id) + 1 : 1;
            AiScene newAiScene = new AiScene();
            newAiScene.Id = uniqueId;
            newAiScene.Title = $"Персонаж {uniqueId}";
            newAiScene.SystemPrompt = "Ты персонаж. Отвечай коротко. Отвечай строго на русском языке!";
            newAiScene.Text = "Новая AI сцена. Опишите здесь, как игрок встречает персонажа.";
            newAiScene.IsQuestMode = false;
            newAiScene.NextSceneId = uniqueId + 1;

            if (SelectedScene is StoryScene currentStoryScene && currentStoryScene.Selection != null)
            {
                var defaultSelection = currentStoryScene.Selection.FirstOrDefault(sel => sel.Name == "Идти дальше" || sel.NextSceneId == currentStoryScene.Id + 1);
                if (defaultSelection != null)
                {
                    defaultSelection.NextSceneId = uniqueId;
                }
            }

            _currQuest.Scenes.Add(newAiScene);
            BaseScenes.Add(newAiScene);

            SelectedScene = newAiScene; // МГНОВЕННО переключаем фокус редактора на новую сцену!
            CalculateGraphCoordinates();
        }

        public void AddPasswordScene()
        {
            int uniqueId = _currQuest.Scenes.Count > 0 ? _currQuest.Scenes.Max(s => s.Id) + 1 : 1;
            PasswordScene newPassScene = new PasswordScene();
            newPassScene.Id = uniqueId;
            newPassScene.Title = $"Дверь {uniqueId}";
            newPassScene.CorrectPassword = "ПАРОЛЬ";
            newPassScene.Text = "Эта дверь заперта. Введите пароль для прохода.";
            newPassScene.NextSceneId = uniqueId + 1;

            if (SelectedScene is StoryScene currentStoryScene && currentStoryScene.Selection != null)
            {
                var defaultSelection = currentStoryScene.Selection.FirstOrDefault(sel => sel.Name == "Идти дальше" || sel.NextSceneId == currentStoryScene.Id + 1);
                if (defaultSelection != null)
                {
                    defaultSelection.NextSceneId = uniqueId;
                }
            }

            _currQuest.Scenes.Add(newPassScene);
            BaseScenes.Add(newPassScene);

            SelectedScene = newPassScene; // МГНОВЕННО переключаем фокус редактора на новую сцену!
            CalculateGraphCoordinates();
        }

        public void AddEndScene()
        {
            int uniqueId = _currQuest.Scenes.Count > 0 ? _currQuest.Scenes.Max(s => s.Id) + 1 : 1;
            EndScene newEndScene = new EndScene();
            newEndScene.Id = uniqueId;
            newEndScene.Title = $"Финал {uniqueId}";
            newEndScene.Text = "Поздравляем! Вы успешно завершили это приключение!";

            if (SelectedScene is StoryScene currentStoryScene && currentStoryScene.Selection != null)
            {
                var defaultSelection = currentStoryScene.Selection.FirstOrDefault(sel => sel.Name == "Идти дальше" || sel.NextSceneId == currentStoryScene.Id + 1);
                if (defaultSelection != null)
                {
                    defaultSelection.NextSceneId = uniqueId;
                }
            }

            _currQuest.Scenes.Add(newEndScene);
            BaseScenes.Add(newEndScene);

            SelectedScene = newEndScene; // МГНОВЕННО переключаем фокус редактора на новую сцену!
            CalculateGraphCoordinates();
        }



        public void RemoveSelectedScene()
        {
            if (SelectedScene == null) return;

            int deletedId = SelectedScene.Id;

            _currQuest.Scenes.Remove(SelectedScene);
            BaseScenes.Remove(SelectedScene);
            SelectedScene = null;

            foreach (var scene in _currQuest.Scenes)
            {
                if (scene is StoryScene storyScene && storyScene.Selection != null)
                {
                    var brokenSelections = storyScene.Selection.Where(s => s.NextSceneId == deletedId).ToList();
                    foreach (var broken in brokenSelections)
                    {
                        storyScene.Selection.Remove(broken);
                    }
                }
                else if (scene is AiScene aiScene && aiScene.NextSceneId == deletedId)
                {
                    aiScene.NextSceneId = 1;
                }
                else if (scene is PasswordScene passwordScene && passwordScene.NextSceneId == deletedId)
                {
                    passwordScene.NextSceneId = 1;
                }
            }

            CalculateGraphCoordinates();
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
                ResetDraftState();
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
                ResetDraftState();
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

                CalculateGraphCoordinates();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка запуска редактора: {ex.Message}");
            }
        }

        public void BackToMenu()
        {
            ResetDraftState();
            RefreshQuestsList();
            IsMenuVisible = true;
            IsGameActive = false;
            IsEditorActive = false;
        }

        public void ExitApp() => Environment.Exit(0);

        public void VerifyPassword()
        {
            if (CurrScene is PasswordScene passwordScene)
            {
                if (!string.IsNullOrEmpty(PlayerPasswordInput) && PlayerPasswordInput.Equals(passwordScene.CorrectPassword, StringComparison.OrdinalIgnoreCase))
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

                var startScene = new StoryScene
                {
                    Id = 1,
                    Title = "Стартовая сцена",
                    Text = "Начало вашего нового приключения. Опишите сюжет здесь!",
                    Selection = new ObservableCollection<Selection>
            {
                new Selection { Name = "Идти дальше", NextSceneId = 2 }
            }
                };

                newQuest.Scenes.Add(startScene);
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


        public async Task GenerateNextSceneWithAi()
        {
            if (SelectedScene == null || SelectedScene is not StoryScene storyScene) return;

            IsAiGenerating = true;
            IsDraftVisible = false;

            var chronologicalPath = new List<BaseScene>();
            var currTrace = SelectedScene;
            var visitedIds = new HashSet<int>();

            while (currTrace != null && !visitedIds.Contains(currTrace.Id))
            {
                chronologicalPath.Insert(0, currTrace);
                visitedIds.Add(currTrace.Id);

                if (currTrace.Id == _currQuest.StartId)
                {
                    break;
                }

                BaseScene? parent = null;
                if (currTrace == SelectedScene && ActiveParentScene != null)
                {
                    parent = ActiveParentScene;
                }
                else
                {
                    foreach (var scene in _currQuest.Scenes)
                    {
                        if (scene is StoryScene parentStory && parentStory.Selection != null)
                        {
                            if (parentStory.Selection.Any(sel => sel.NextSceneId == currTrace.Id))
                            {
                                parent = scene;
                                break;
                            }
                        }
                        else if (scene is AiScene parentAi && parentAi.NextSceneId == currTrace.Id)
                        {
                            parent = scene;
                            break;
                        }
                        else if (scene is PasswordScene parentPass && parentPass.NextSceneId == currTrace.Id)
                        {
                            parent = scene;
                            break;
                        }
                    }
                }

                currTrace = parent;
            }

            string lastAction = "Идти дальше";
            string historyText = "ХРОНОЛОГИЯ ВСЕХ ПРЕДЫДУЩИХ СОБЫТИЙ ИГРЫ:\n";
            for (int i = 0; i < chronologicalPath.Count; i++)
            {
                var s = chronologicalPath[i];
                string speaker = string.IsNullOrEmpty(s.CharacterName) ? "Рассказчик" : s.CharacterName;

                if (i == chronologicalPath.Count - 1)
                {
                    historyText += $"[ТЕКУЩАЯ СЦЕНА #{s.Id} \"{s.Title}\"]\n{speaker}: \"{s.Text}\"\n";
                }
                else
                {
                    string choiceText = "Идти дальше";
                    var nextScene = chronologicalPath[i + 1];
                    if (s is StoryScene parentStory && parentStory.Selection != null)
                    {
                        var matchingSel = parentStory.Selection.FirstOrDefault(sel => sel.NextSceneId == nextScene.Id);
                        if (matchingSel != null)
                        {
                            choiceText = matchingSel.Name;
                        }
                    }

                    if (i == chronologicalPath.Count - 2)
                    {
                        lastAction = choiceText;
                    }

                    historyText += $"Шаг {i + 1} (Сцена #{s.Id} \"{s.Title}\") -> {speaker}: \"{s.Text}\"\n";
                    historyText += $"Игрок выбрал действие: \"{choiceText}\" -> перешел к следующей сцене.\n\n";
                }
            }

            string prompt = $"ВНИМАНИЕ: Это абсолютно новая, самостоятельная история! Полностью забудь про другие квесты, леса, мосты, конверты или старых персонажей из предыдущих сессий.\n\n" +
                    $"Я пишу текстовый интерактивный квест под названием \"{_currQuest.Title}\".\n\n" +
                    $"{historyText}\n" +
                    $"ПОСЛЕДНЕЕ ДЕЙСТВИЕ ИГРОКА: \"{lastAction}\".\n\n" +
                    $"Придумай продолжение сюжета, которое произойдет сразу после ТЕКУЩЕЙ СЦЕНЫ.\n" +
                    $"ВНИМАНИЕ: Новая сцена должна быть прямым следствием действия \"{lastAction}\". Категорически запрещено противоречить выбору игрока!\n" +
                    $"ПИШИ СТРОГО НА РУССКОМ ЯЗЫКЕ. Использование английского или любого другого языка полностью запрещено!\n" +
                    $"ОГРАНИЧЕНИЕ ПО ОБЪЕМУ: Текст новой сцены должен быть СТРОГО КОРОТКИМ (не более 4-6 предложений!).\n" +
                    $"Выдай ответ СТРОГО в следующем формате (без лишних слов и квадратных скобок):\n" +
                    $"КНОПКА: [Короткий текст действия для кнопки выбора на русском, до 5 слов]\n" +
                    $"СЦЕНА: [Текст продолжения истории на русском]";

            _activeDraftType = "new_continuation";
            DraftChoiceLabel = "Текст для будущей кнопки выбора:";
            DraftSceneLabel = "Текст для новой сцены:";
            IsDraftChoiceVisible = true;
            IsDraftApproveContinuationVisible = true;
            IsDraftApproveFillStoryVisible = false;
            IsDraftApprovePasswordVisible = false;
            IsDraftApproveAiVisible = false;

            try
            {
                string response = await _aiService.GetResponseAsync(prompt, "Ты — ассистент писателя. Пиши текст ИСКЛЮЧИТЕЛЬНО НА РУССКОМ ЯЗЫКЕ, используя только кириллицу. Твоя главная задача — строго следовать последнему выбору игрока и не противоречить ему!");

                string[] buttonKeywords = { "КНОПКА:", "КОНВОЙ:", "КОНПКА:", "ВЫБОР:", "ПЕРЕХОД:", "BUTTON:" };
                int buttonIdx = -1;
                int keywordLength = 7;

                foreach (var keyword in buttonKeywords)
                {
                    buttonIdx = response.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
                    if (buttonIdx != -1)
                    {
                        keywordLength = keyword.Length;
                        break;
                    }
                }

                int sceneIdx = response.IndexOf("СЦЕНА:", StringComparison.OrdinalIgnoreCase);

                if (buttonIdx != -1 && sceneIdx != -1)
                {
                    DraftChoiceText = response.Substring(buttonIdx + keywordLength, sceneIdx - (buttonIdx + keywordLength)).Trim().Trim('[', ']');
                    DraftSceneText = response.Substring(sceneIdx + 6).Trim().Trim('[', ']');
                }
                else
                {
                    DraftChoiceText = "Идти дальше";
                    DraftSceneText = response;
                }

                DraftComment = string.Empty;
                IsDraftVisible = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка генерации: {ex.Message}");
            }
            finally
            {
                IsAiGenerating = false;
            }
        }
        public async Task FillCurrentSceneWithAi()
        {
            if (SelectedScene == null) return;

            IsAiGenerating = true;
            IsDraftVisible = false;

            var chronologicalPath = new List<BaseScene>();
            var currTrace = SelectedScene;
            var visitedIds = new HashSet<int>();

            while (currTrace != null && !visitedIds.Contains(currTrace.Id))
            {
                chronologicalPath.Insert(0, currTrace);
                visitedIds.Add(currTrace.Id);

                if (currTrace.Id == _currQuest.StartId)
                {
                    break;
                }

                BaseScene? parent = null;
                if (currTrace == SelectedScene && ActiveParentScene != null)
                {
                    parent = ActiveParentScene;
                }
                else
                {
                    foreach (var scene in _currQuest.Scenes)
                    {
                        if (scene is StoryScene parentStory && parentStory.Selection != null)
                        {
                            if (parentStory.Selection.Any(sel => sel.NextSceneId == currTrace.Id))
                            {
                                parent = scene;
                                break;
                            }
                        }
                        else if (scene is AiScene parentAi && parentAi.NextSceneId == currTrace.Id)
                        {
                            parent = scene;
                            break;
                        }
                        else if (scene is PasswordScene parentPass && parentPass.NextSceneId == currTrace.Id)
                        {
                            parent = scene;
                            break;
                        }
                    }
                }

                currTrace = parent;
            }

            // Находим последнее действие игрока
            string lastAction = "Идти дальше";
            string historyText = "ХРОНОЛОГИЯ ВСЕХ ПРЕДЫДУЩИХ СОБЫТИЙ ИГРЫ:\n";
            for (int i = 0; i < chronologicalPath.Count; i++)
            {
                var s = chronologicalPath[i];
                string speaker = string.IsNullOrEmpty(s.CharacterName) ? "Рассказчик" : s.CharacterName;

                if (i == chronologicalPath.Count - 1)
                {
                    historyText += $"[ТЕКУЩАЯ СЦЕНА #{s.Id} \"{s.Title}\"]\n{speaker}: \"{s.Text}\"\n";
                }
                else
                {
                    string choiceText = "Идти дальше";
                    var nextScene = chronologicalPath[i + 1];
                    if (s is StoryScene parentStory && parentStory.Selection != null)
                    {
                        var matchingSel = parentStory.Selection.FirstOrDefault(sel => sel.NextSceneId == nextScene.Id);
                        if (matchingSel != null)
                        {
                            choiceText = matchingSel.Name;
                        }
                    }

                    if (i == chronologicalPath.Count - 2)
                    {
                        lastAction = choiceText; // Запоминаем самое последнее действие
                    }

                    historyText += $"Шаг {i + 1} (Сцена #{s.Id} \"{s.Title}\") -> {speaker}: \"{s.Text}\"\n";
                    historyText += $"Игрок выбрал действие: \"{choiceText}\" -> перешел к следующей сцене.\n\n";
                }
            }

            string prompt = $"ВНИМАНИЕ: Это абсолютно новая, самостоятельная история! Полностью забудь про другие квесты, леса, мосты, конверты или старых персонажей из предыдущих сессий.\n\n" +
                    $"Я пишу текстовый квест под названием \"{_currQuest.Title}\".\n\n" +
                    $"{historyText}\n" +
                    $"ПОСЛЕДНЕЕ ДЕЙСТВИЕ ИГРОКА: \"{lastAction}\".\n\n" +
                    $"ТРЕБОВАНИЕ: Напиши подробный текст для сцены #{SelectedScene.Id} как прямое следствие действия \"{lastAction}\".\n" +
                    $"ВНИМАНИЕ: Если игрок выбрал действие \"{lastAction}\", сцена должна описывать последствия ИМЕННО ЭТОГО ВЫБОРА. Категорически запрещено совершать противоположные действия.\n" +
                    $"ПИШИ СТРОГО НА РУССКОМ ЯЗЫКЕ. Использование английского языка полностью запрещено!\n" +
                    $"ОГРАНИЧЕНИЕ ПО ОБЪЕМУ: Пиши строго коротко (не более 4-6 предложений, 1 абзац).\n" +
                    $"Выдай ответ СТРОГО в следующем формате:\n" +
                    $"СЦЕНА: [Текст сцены на русском языке]";

            _activeDraftType = "fill_story";
            DraftSceneLabel = "Новый текст для текущей сцены:";
            IsDraftChoiceVisible = false;
            IsDraftApproveContinuationVisible = false;
            IsDraftApproveFillStoryVisible = true;
            IsDraftApprovePasswordVisible = false;
            IsDraftApproveAiVisible = false;

            try
            {
                string response = await _aiService.GetResponseAsync(prompt, "Ты — ассистент писателя. Пиши текст ИСКЛЮЧИТЕЛЬНО НА РУССКОМ ЯЗЫКЕ, используя только кириллицу. Твоя главная задача — строго следовать последнему выбору игрока и не противоречить ему!");

                int sceneIdx = response.IndexOf("СЦЕНА:", StringComparison.OrdinalIgnoreCase);
                if (sceneIdx != -1)
                {
                    DraftSceneText = response.Substring(sceneIdx + 6).Trim().Trim('[', ']');
                }
                else
                {
                    DraftSceneText = response.Trim();
                }

                DraftComment = string.Empty;
                IsDraftVisible = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка заполнения сцены: {ex.Message}");
            }
            finally
            {
                IsAiGenerating = false;
            }
        }

        public async Task GeneratePasswordSceneContentWithAi()
        {
            if (SelectedScene == null || SelectedScene is not PasswordScene passwordScene) return;

            IsAiGenerating = true;
            IsDraftVisible = false;

            string prompt = $"ВНИМАНИЕ: Это абсолютно новая, самостоятельная история! Полностью забудь про другие квесты, леса, мосты, конверты или старых персонажей из предыдущих сессий.\n\n" +
                    $"Я пишу текстовый квест под названием \"{_currQuest.Title}\".\n\n" +
                    $"Придумай интересную загадку для закрытой двери (Сцена #{passwordScene.Id}).\n" +
                    $"ПИШИ СТРОГО НА РУССКОМ ЯЗЫКЕ. Использование английского языка полностью запрещено!\n" +
                    $"Выдай ответ строго на русском языке в формате:\n" +
                    $"ЗАГАДКА: [Текст загадки или описание запертой двери на русском]\n" +
                    $"ПАРОЛЬ: [ОДНО слово-ответ капслоком на русском языке]";

            _activeDraftType = "generate_password";
            DraftChoiceLabel = "Сгенерированный правильный пароль:";
            DraftSceneLabel = "Текст загадки:";
            IsDraftChoiceVisible = true;
            IsDraftApproveContinuationVisible = false;
            IsDraftApproveFillStoryVisible = false;
            IsDraftApprovePasswordVisible = true;
            IsDraftApproveAiVisible = false;

            try
            {
                string response = await _aiService.GetResponseAsync(prompt, "Пиши текст ИСКЛЮЧИТЕЛЬНО НА РУССКОМ ЯЗЫКЕ, используя только кириллицу. Использование любых иностранных букв, слов, чешских символов (píše) или английских фраз (tells you) СТРОГО ЗАПРЕЩЕНО. Пиши чистым русским литературным языком!");

                int riddleIdx = response.IndexOf("ЗАГАДКА:", StringComparison.OrdinalIgnoreCase);
                int passIdx = response.IndexOf("ПАРОЛЬ:", StringComparison.OrdinalIgnoreCase);

                if (riddleIdx != -1 && passIdx != -1)
                {
                    DraftSceneText = response.Substring(riddleIdx + 8, passIdx - (riddleIdx + 8)).Trim().Trim('[', ']');
                    DraftChoiceText = response.Substring(passIdx + 7).Trim().Trim('[', ']', '.').ToUpper();
                }
                else
                {
                    DraftSceneText = response;
                    DraftChoiceText = "ОТВЕТ";
                }

                DraftComment = string.Empty;
                IsDraftVisible = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка генерации загадки: {ex.Message}");
            }
            finally
            {
                IsAiGenerating = false;
            }
        }

        public async Task GenerateAiSceneContentWithAi()
        {
            if (SelectedScene == null || SelectedScene is not AiScene aiScene) return;

            IsAiGenerating = true;
            IsDraftVisible = false;

            var chronologicalPath = new List<BaseScene>();
            var currTrace = SelectedScene;
            var visitedIds = new HashSet<int>();

            while (currTrace != null && !visitedIds.Contains(currTrace.Id))
            {
                chronologicalPath.Insert(0, currTrace);
                visitedIds.Add(currTrace.Id);

                if (currTrace.Id == _currQuest.StartId)
                {
                    break;
                }

                BaseScene? parent = null;
                if (currTrace == SelectedScene && ActiveParentScene != null)
                {
                    parent = ActiveParentScene;
                }
                else
                {
                    foreach (var scene in _currQuest.Scenes)
                    {
                        if (scene is StoryScene parentStory && parentStory.Selection != null)
                        {
                            if (parentStory.Selection.Any(sel => sel.NextSceneId == currTrace.Id))
                            {
                                parent = scene;
                                break;
                            }
                        }
                        else if (scene is AiScene parentAi && parentAi.NextSceneId == currTrace.Id)
                        {
                            parent = scene;
                            break;
                        }
                        else if (scene is PasswordScene parentPass && parentPass.NextSceneId == currTrace.Id)
                        {
                            parent = scene;
                            break;
                        }
                    }
                }

                currTrace = parent;
            }

            string lastAction = "Идти дальше";
            string historyText = "ХРОНОЛОГИЯ ВСЕХ ПРЕДЫДУЩИХ СОБЫТИЙ ИГРЫ:\n";
            for (int i = 0; i < chronologicalPath.Count; i++)
            {
                var s = chronologicalPath[i];
                string speaker = string.IsNullOrEmpty(s.CharacterName) ? "Рассказчик" : s.CharacterName;

                if (i == chronologicalPath.Count - 1)
                {
                    historyText += $"[ТЕКУЩАЯ СЦЕНА #{s.Id} \"{s.Title}\"]\n{speaker}: \"{s.Text}\"\n";
                }
                else
                {
                    string choiceText = "Идти дальше";
                    var nextScene = chronologicalPath[i + 1];
                    if (s is StoryScene parentStory && parentStory.Selection != null)
                    {
                        var matchingSel = parentStory.Selection.FirstOrDefault(sel => sel.NextSceneId == nextScene.Id);
                        if (matchingSel != null)
                        {
                            choiceText = matchingSel.Name;
                        }
                    }

                    if (i == chronologicalPath.Count - 2)
                    {
                        lastAction = choiceText;
                    }

                    historyText += $"Шаг {i + 1} (Сцена #{s.Id} \"{s.Title}\") -> {speaker}: \"{s.Text}\"\n";
                    historyText += $"Игрок выбрал действие: \"{choiceText}\" -> перешел к следующей сцене.\n\n";
                }
            }

            string prompt = $"ВНИМАНИЕ: Это абсолютно новая, самостоятельная история! Полностью забудь про другие квесты, леса, мосты, конверты или старых персонажей из предыдущих сессий.\n\n" +
                    $"Я пишу текстовый квест под названием \"{_currQuest.Title}\".\n\n" +
                    $"{historyText}\n" +
                    $"ПОСЛЕДНЕЕ ДЕЙСТВИЕ ИГРОКА: \"{lastAction}\".\n\n" +
                    $"Придумай описание встречи и системный промпт (роль ИИ) для персонажа на Сцене #{aiScene.Id}.\n" +
                    $"ВНИМАНИЕ: Сцена встречи должна СТРОГО логически следовать из предыстории квеста выше! Не выдумывай новых случайных персонажей (например, стариков или лесные мосты), если предыстория четко указывает другую тему.\n" +
                    $"ПИШИ СТРОГО НА РУССКОМ ЯЗЫКЕ. Использование английского языка полностью запрещено!\n" +
                    $"Выдай ответ СТРОГО на русском языке в формате:\n" +
                    $"ОПИСАНИЕ: [Как игрок видит этого конкретного персонажа и его первая реплика на русском]\n" +
                    $"ИНСТРУКЦИЯ: [Короткая системная инструкция ИИ, как этот персонаж должен вести диалог в чате. Напиши её от третьего лица. В конце инструкции ОБЯЗАТЕЛЬНО допиши: 'Отвечай строго на русском языке!']";

            _activeDraftType = "generate_ai";
            DraftChoiceLabel = "Системные инструкции (Промпт персонажа):";
            DraftSceneLabel = "Описание встречи с персонажем:";
            IsDraftChoiceVisible = true;
            IsDraftApproveContinuationVisible = false;
            IsDraftApproveFillStoryVisible = false;
            IsDraftApprovePasswordVisible = false;
            IsDraftApproveAiVisible = true;

            try
            {
                string response = await _aiService.GetResponseAsync(prompt, "Ты — сценарист персонажей. Пиши текст ИСКЛЮЧИТЕЛЬНО НА РУССКОМ ЯЗЫКЕ, используя только кириллицу. Твоя главная задача — строго следовать сюжетному контексту предыстории!");

                int descIdx = response.IndexOf("ОПИСАНИЕ:", StringComparison.OrdinalIgnoreCase);
                int instIdx = response.IndexOf("ИНСТРУКЦИЯ:", StringComparison.OrdinalIgnoreCase);

                if (descIdx != -1 && instIdx != -1)
                {
                    DraftSceneText = response.Substring(descIdx + 9, instIdx - (descIdx + 9)).Trim().Trim('[', ']');
                    DraftChoiceText = response.Substring(instIdx + 11).Trim().Trim('[', ']');
                }
                else
                {
                    DraftSceneText = response;
                    DraftChoiceText = "Ты персонаж. Отвечай коротко. Отвечай строго на русском языке!";
                }

                DraftComment = string.Empty;
                IsDraftVisible = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка генерации персонажа: {ex.Message}");
            }
            finally
            {
                IsAiGenerating = false;
            }
        }


        public async Task RegenerateDraft()
        {
            if (SelectedScene == null || string.IsNullOrWhiteSpace(DraftComment)) return;

            IsAiGenerating = true;

            string promptContext = "";
            string responseFormatPrompt = "";

            if (_activeDraftType == "new_continuation")
            {
                promptContext = $"Для сюжетной сцены #{SelectedScene.Id} ранее было создано продолжение:\n" +
                                $"Кнопка: {DraftChoiceText}\n" +
                                $"Текст новой сцены: {DraftSceneText}";

                responseFormatPrompt = $"Выдай ответ СТРОГО в формате:\n" +
                                       $"КНОПКА: [название действия]\n" +
                                       $"СЦЕНА: [текст новой сцены]";
            }
            else if (_activeDraftType == "fill_story")
            {
                promptContext = $"Для сцены #{SelectedScene.Id} ранее был сгенерирован текст:\n" +
                                $"Текст сцены: {DraftSceneText}";

                responseFormatPrompt = $"Выдай ответ СТРОГО в формате:\n" +
                                       $"СЦЕНА: [текст сцены]";
            }
            else if (_activeDraftType == "generate_password")
            {
                promptContext = $"Ранее была создана дверь с паролем:\n" +
                                $"Загадка: {DraftSceneText}\n" +
                                $"Пароль: {DraftChoiceText}";

                responseFormatPrompt = $"Выдай ответ СТРОГО в формате:\n" +
                                       $"ЗАГАДКА: [текст загадки]\n" +
                                       $"ПАРОЛЬ: [слово капслоком]";
            }
            else if (_activeDraftType == "generate_ai")
            {
                promptContext = $"Ранее была создана встреча с персонажем:\n" +
                                $"Описание: {DraftSceneText}\n" +
                                $"Инструкция ИИ: {DraftChoiceText}";

                responseFormatPrompt = $"Выдай ответ СТРОГО в формате:\n" +
                                       $"ОПИСАНИЕ: [как игрок видит персонажа]\n" +
                                       $"ИНСТРУКЦИЯ: [инструкция ИИ, веди диалог на русском]";
            }

            string prompt = $"Я пишу текстовый квест.\n\n" +
                            $"{promptContext}\n\n" +
                            $"ПИШИ СТРОГО НА РУССКОМ ЯЗЫКЕ. Использование английского языка полностью запрещено!\n" +
                            $"Переделай этот черновик с учетом пожелания автора: \"{DraftComment}\".\n" +
                            $"{responseFormatPrompt}";

            try
            {
                string response = await _aiService.GetResponseAsync(prompt, "Ты ассистент писателя. Пиши текст ИСКЛЮЧИТЕЛЬНО НА РУССКОМ ЯЗЫКЕ, используя только кириллицу. Использование любых иностранных букв, слов, чешских символов (píše) или английских фраз (tells you) СТРОГО ЗАПРЕЩЕНО. Пиши чистым русским литературным языком!");

                if (_activeDraftType == "new_continuation")
                {
                    string[] buttonKeywords = { "КНОПКА:", "КОНВОЙ:", "КОНПКА:", "ВЫБОР:", "ПЕРЕХОД:", "BUTTON:" };
                    int buttonIdx = -1;
                    int keywordLength = 7;

                    foreach (var keyword in buttonKeywords)
                    {
                        buttonIdx = response.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
                        if (buttonIdx != -1)
                        {
                            keywordLength = keyword.Length;
                            break;
                        }
                    }

                    int sceneIdx = response.IndexOf("СЦЕНА:", StringComparison.OrdinalIgnoreCase);

                    if (buttonIdx != -1 && sceneIdx != -1)
                    {
                        DraftChoiceText = response.Substring(buttonIdx + keywordLength, sceneIdx - (buttonIdx + keywordLength)).Trim().Trim('[', ']');
                        DraftSceneText = response.Substring(sceneIdx + 6).Trim().Trim('[', ']');
                    }
                }
                else if (_activeDraftType == "fill_story")
                {
                    int sceneIdx = response.IndexOf("СЦЕНА:", StringComparison.OrdinalIgnoreCase);
                    if (sceneIdx != -1)
                    {
                        DraftSceneText = response.Substring(sceneIdx + 6).Trim().Trim('[', ']');
                    }
                    else
                    {
                        DraftSceneText = response.Trim();
                    }
                }
                else if (_activeDraftType == "generate_password")
                {
                    int riddleIdx = response.IndexOf("ЗАГАДКА:", StringComparison.OrdinalIgnoreCase);
                    int passIdx = response.IndexOf("ПАРОЛЬ:", StringComparison.OrdinalIgnoreCase);

                    if (riddleIdx != -1 && passIdx != -1)
                    {
                        DraftSceneText = response.Substring(riddleIdx + 8, passIdx - (riddleIdx + 8)).Trim().Trim('[', ']');
                        DraftChoiceText = response.Substring(passIdx + 7).Trim().Trim('[', ']', '.').ToUpper();
                    }
                }
                else if (_activeDraftType == "generate_ai")
                {
                    int descIdx = response.IndexOf("ОПИСАНИЕ:", StringComparison.OrdinalIgnoreCase);
                    int instIdx = response.IndexOf("ИНСТРУКЦИЯ:", StringComparison.OrdinalIgnoreCase);

                    if (descIdx != -1 && instIdx != -1)
                    {
                        DraftSceneText = response.Substring(descIdx + 9, instIdx - (descIdx + 9)).Trim().Trim('[', ']');
                        DraftChoiceText = response.Substring(instIdx + 11).Trim().Trim('[', ']');
                    }
                }

                DraftComment = string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка изменения черновика: {ex.Message}");
            }
            finally
            {
                IsAiGenerating = false;
            }
        }


        public void ApproveDraft(string sceneType)
        {
            if (SelectedScene == null || SelectedScene is not StoryScene storyScene) return;

            int uniqueId = _currQuest.Scenes.Count > 0 ? _currQuest.Scenes.Max(s => s.Id) + 1 : 1;
            BaseScene newScene;

            if (sceneType == "password")
            {
                newScene = new PasswordScene
                {
                    Id = uniqueId,
                    Title = $"Преграда у сцены {storyScene.Id}",
                    Text = DraftSceneText,
                    CorrectPassword = "ПАРОЛЬ",
                    NextSceneId = 1
                };
            }
            else if (sceneType == "ai")
            {
                newScene = new AiScene
                {
                    Id = uniqueId,
                    Title = $"Разговор у сцены {storyScene.Id}",
                    Text = DraftSceneText,
                    SystemPrompt = "Ты персонаж. Отвечай коротко. Отвечай строго на русском языке!",
                    IsQuestMode = false,
                    NextSceneId = 1
                };
            }
            else if (sceneType == "end")
            {
                newScene = new EndScene
                {
                    Id = uniqueId,
                    Title = $"Финал у сцены {storyScene.Id}",
                    Text = DraftSceneText
                };
            }
            else
            {
                newScene = new StoryScene
                {
                    Id = uniqueId,
                    Title = $"Продолжение сцены {storyScene.Id}",
                    Text = DraftSceneText,
                    Selection = new ObservableCollection<Selection>
                    {
                        new Selection { Name = "Идти дальше", NextSceneId = uniqueId + 1 }
                    }
                };
            }

            _currQuest.Scenes.Add(newScene);
            BaseScenes.Add(newScene);

            Selection selection = new Selection();
            selection.NextSceneId = uniqueId;
            selection.Name = DraftChoiceText;

            storyScene.Selection.Add(selection);

            IsDraftVisible = false;

            var temp = SelectedScene;
            SelectedScene = null;
            SelectedScene = temp;
            CalculateGraphCoordinates();

        }

        public void ApproveFillStory()
        {
            if (SelectedScene == null) return;

            SelectedScene.Text = DraftSceneText;
            IsDraftVisible = false;

            var temp = SelectedScene;
            SelectedScene = null;
            SelectedScene = temp;
        }

        public void ApprovePassword()
        {
            if (SelectedScene == null || SelectedScene is not PasswordScene passwordScene) return;

            passwordScene.Text = DraftSceneText;
            passwordScene.CorrectPassword = DraftChoiceText;
            IsDraftVisible = false;

            var temp = SelectedScene;
            SelectedScene = null;
            SelectedScene = temp;
        }

        public void ApproveAi()
        {
            if (SelectedScene == null || SelectedScene is not AiScene aiScene) return;

            aiScene.Text = DraftSceneText;
            aiScene.SystemPrompt = DraftChoiceText;
            IsDraftVisible = false;

            var temp = SelectedScene;
            SelectedScene = null;
            SelectedScene = temp;
        }

        public void CancelDraft()
        {
            IsDraftVisible = false;
        }

        private void ResetDraftState()
        {
            DraftChoiceText = string.Empty;
            DraftComment = string.Empty;
            DraftSceneText = string.Empty;
            IsDraftVisible = false;
            IsAiGenerating = false;
        }

        public void RemoveSpecificSelection(Selection sel)
        {
            if (SelectedScene is StoryScene storyScene && sel != null)
            {
                storyScene.Selection.Remove(sel);
                if (SelectedSelection == sel) SelectedSelection = null;
            }
        }

        public void ToggleGraph()
        {
            IsGraphVisible = !IsGraphVisible;
        }

        public void SelectSceneFromGraph(BaseScene scene)
        {
            SelectedScene = scene;
        }

        public void CalculateGraphCoordinates()
        {
            if (_currQuest == null || _currQuest.Scenes == null || _currQuest.Scenes.Count == 0) return;

            foreach (var scene in _currQuest.Scenes)
            {
                scene.VisualX = 0;
                scene.VisualY = 0;
            }

            var depthDict = new Dictionary<int, int>();
            var queue = new Queue<int>();

            int startId = _currQuest.StartId;
            depthDict[startId] = 0;
            queue.Enqueue(startId);

            while (queue.Count > 0)
            {
                int currentId = queue.Dequeue();
                int currentDepth = depthDict[currentId];

                var scene = _questService.GetScenebyId(_currQuest, currentId);
                if (scene == null) continue;

                var childIds = new List<int>();
                if (scene is StoryScene storyScene && storyScene.Selection != null)
                {
                    foreach (var sel in storyScene.Selection)
                    {
                        childIds.Add(sel.NextSceneId);
                    }
                }
                else if (scene is AiScene aiScene)
                {
                    childIds.Add(aiScene.NextSceneId);
                }
                else if (scene is PasswordScene passwordScene)
                {
                    childIds.Add(passwordScene.NextSceneId);
                }

                foreach (var childId in childIds)
                {
                    if (!depthDict.ContainsKey(childId))
                    {
                        depthDict[childId] = currentDepth + 1;
                        queue.Enqueue(childId);
                    }
                }
            }

            foreach (var scene in _currQuest.Scenes)
            {
                if (!depthDict.ContainsKey(scene.Id))
                {
                    depthDict[scene.Id] = 0;
                }
            }

            var columns = new Dictionary<int, List<BaseScene>>();
            foreach (var scene in _currQuest.Scenes)
            {
                int depth = depthDict[scene.Id];
                if (!columns.ContainsKey(depth))
                {
                    columns[depth] = new List<BaseScene>();
                }
                columns[depth].Add(scene);
            }

            double colWidth = 320;
            double rowHeight = 140;

            foreach (var pair in columns)
            {
                int colIndex = pair.Key;
                var scenesInCol = pair.Value;

                // Сортируем сцены внутри колонки по ID, чтобы они шли строго по порядку сверху вниз!
                scenesInCol.Sort((a, b) => a.Id.CompareTo(b.Id));

                double startY = 30;
                for (int i = 0; i < scenesInCol.Count; i++)
                {
                    scenesInCol[i].VisualX = colIndex * colWidth + 20;
                    scenesInCol[i].VisualY = i * rowHeight + startY;
                }
            }

            GraphLinks.Clear();
            foreach (var scene in _currQuest.Scenes)
            {
                var childIds = new List<int>();
                if (scene is StoryScene storyScene && storyScene.Selection != null)
                {
                    foreach (var sel in storyScene.Selection)
                    {
                        childIds.Add(sel.NextSceneId);
                    }
                }
                else if (scene is AiScene aiScene)
                {
                    childIds.Add(aiScene.NextSceneId);
                }
                else if (scene is PasswordScene passwordScene)
                {
                    childIds.Add(passwordScene.NextSceneId);
                }

                foreach (var childId in childIds)
                {
                    var childScene = _questService.GetScenebyId(_currQuest, childId);
                    if (childScene != null)
                    {
                        GraphLinks.Add(new GraphLink
                        {
                            Start = new Point(scene.VisualX + 250, scene.VisualY + 50),
                            End = new Point(childScene.VisualX, childScene.VisualY + 50),
                            ArrowPos = new Point(childScene.VisualX - 8, childScene.VisualY + 50 - 5)
                        });
                    }
                }
            }
        }

        public void ApplySelectionChanges()
        {
            CalculateGraphCoordinates();
        }
    }
    

    public class GraphLink
    {
        public Point Start { get; set; }
        public Point End { get; set; }
        public Point ArrowPos { get; set; }
    }
}