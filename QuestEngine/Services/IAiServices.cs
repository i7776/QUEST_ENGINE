using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace QuestEngine.Services
{
    public interface IAiServices
    {
        Task<string> GetResponseAsync(string prompt, string systemInstructions);
    }
}
