using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace QuestEngine.Models
{
    public class StoryScene : BaseScene
    {
        public ObservableCollection<Selection>? Selection { get; set; } = new ObservableCollection<Selection>();
    }
}
