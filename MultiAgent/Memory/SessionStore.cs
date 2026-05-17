using System.Collections.Concurrent;
using Microsoft.SemanticKernel.ChatCompletion;

namespace MultiAgent.Memory
{
    public class SessionStore
    {
        private readonly ConcurrentDictionary<string, ChatHistory> _sessions = new ConcurrentDictionary<string, ChatHistory>();

        public ChatHistory GetOrCreateThread(string threadId)
        {
            return _sessions.GetOrAdd(threadId, id => new ChatHistory());
        }

        public void ClearSession(string threadId)
        {
            _sessions.TryRemove(threadId, out ChatHistory? removedHistory);
        }
    }
}