using QuestEngine.Models;
using QuestEngine.Services;
using ReactiveUI;

namespace QuestEngine.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private readonly IQuestService _questService;
        private Quest _currQuest;
        private BaseScene _currScene;

        public BaseScene CurrScene
        {
            get => _currScene;
            set => this.RaiseAndSetIfChanged(ref _currScene, value);
        }

        public MainWindowViewModel()
        {
            _questService = new QuestServices();
            _currQuest = _questService.GetQuest();
            CurrScene = _questService.GetScenebyId(_currQuest, 1);
        }
    }
}
