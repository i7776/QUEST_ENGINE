using Avalonia.Media.Imaging;
using QuestEngine.Models;
using QuestEngine.Services;
using ReactiveUI;
using System;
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


        public MainWindowViewModel()
        {
            _questService = new QuestServices();
            _aiService = new OllamaService();
            try
            {
                _currQuest = _questService.LoadQuest("quest.json");
                CurrScene = _questService.GetScenebyId(_currQuest, _currQuest.StartId);
            }
            catch (Exception ex)
            {
                _currQuest = _questService.GetQuest();
                CurrScene = _questService.GetScenebyId(_currQuest, 1);
            }
        }

        public void Navigate(int id)
        {
            var nextScene = _questService.GetScenebyId(_currQuest, id);

            if (nextScene != null)
            { 
                CurrScene = nextScene;
            }

            this.RaisePropertyChanged(nameof(CurrBackground));
            this.RaisePropertyChanged(nameof(CurrSprite));
        }

        public async Task SendToAi()
        {
            if (string.IsNullOrWhiteSpace(UserInput)) return;

            if (CurrScene is AiScene aiScene)
            {
                string prompt = UserInput;
                UserInput = "Llama думает..."; 

                var response = await _aiService.GetResponseAsync(prompt, aiScene.SystemPrompt);

                aiScene.Text += $"\n\nВы: {prompt}\nОтвет: {response}";
                UserInput = string.Empty;
                var tempScene = CurrScene;
                CurrScene = null;
                CurrScene = tempScene;
            }

            this.RaisePropertyChanged(nameof(CurrBackground));
            this.RaisePropertyChanged(nameof(CurrSprite));
        }


    }
}
